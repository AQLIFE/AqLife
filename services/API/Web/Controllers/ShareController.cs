using AqLife.Domain.Entities.Share;
using AqLife.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AqLife.Web.Controllers;

[ApiController, Route("[controller]")]
public sealed class ShareController(AppStorage storage) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<IReadOnlyList<ShareDto>> Search(
        [FromQuery] ShareContentType? contentType,
        [FromQuery] SharePlatform? platform,
        [FromQuery] string? keyword,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 30,
        CancellationToken ct = default)
    {
        var query = storage.Shares.AsNoTracking().Include(x => x.BackupSources).AsQueryable();

        if (contentType.HasValue)
            query = query.Where(x => x.ContentType == contentType.Value);
        if (platform.HasValue)
            query = query.Where(x => x.Platform == platform.Value);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(x => x.Title.Contains(term)
                || (x.Creator != null && x.Creator.Contains(term))
                || (x.Description != null && x.Description.Contains(term)));
        }

        var items = await query
            .OrderByDescending(x => x.SharedAt)
            .ThenByDescending(x => x.CreatedAt)
            .Skip(Math.Max(0, skip))
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync(ct);

        return items.Select(ToDto).ToArray();
    }

    [HttpGet("{uid:guid}"), AllowAnonymous]
    public async Task<ActionResult<ShareDto>> GetById(Guid uid, CancellationToken ct)
    {
        var entity = await storage.Shares.AsNoTracking()
            .Include(x => x.BackupSources)
            .SingleOrDefaultAsync(x => x.UID == uid, ct);

        return entity is null ? NotFound() : Ok(ToDto(entity));
    }

    [HttpPost, Authorize]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateShareRequest request, CancellationToken ct)
    {
        try
        {
            var entity = new ShareEntity(
                request.Title,
                request.OriginalUrl,
                request.ContentType,
                request.Platform,
                request.Creator,
                request.Description,
                request.PublishedAt,
                request.CoverUrl,
                request.CoverSourceUrl);

            if (request.SharedAt.HasValue)
                entity.SetSharedAt(request.SharedAt.Value);

            foreach (var backup in request.BackupSources ?? [])
            {
                entity.BackupSources.Add(new ShareBackupSourceEntity(
                    entity.UID, backup.AccessMethod, backup.BackupUrl, backup.Priority));
            }

            await storage.Shares.AddAsync(entity, ct);
            await storage.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(GetById), new { uid = entity.UID }, entity.UID);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{uid:guid}"), Authorize]
    public async Task<ActionResult<Guid>> Update(Guid uid, [FromBody] UpdateShareRequest request, CancellationToken ct)
    {
        var entity = await storage.Shares.Include(x => x.BackupSources)
            .SingleOrDefaultAsync(x => x.UID == uid, ct);
        if (entity is null)
            return NotFound();

        try
        {
            entity.UpdateMetadata(
                request.Title,
                request.OriginalUrl,
                request.ContentType,
                request.Platform,
                request.Creator,
                request.Description,
                request.PublishedAt);
            entity.SetCover(request.CoverUrl, request.CoverSourceUrl);
            if (request.SharedAt.HasValue)
                entity.SetSharedAt(request.SharedAt.Value);

            await storage.SaveChangesAsync(ct);
            return Ok(entity.UID);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{uid:guid}"), Authorize]
    public async Task<IActionResult> Delete(Guid uid, CancellationToken ct)
    {
        var entity = await storage.Shares.SingleOrDefaultAsync(x => x.UID == uid, ct);
        if (entity is null)
            return NotFound();

        storage.Shares.Remove(entity);
        await storage.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpPost("{uid:guid}/backup-sources"), Authorize]
    public async Task<ActionResult<ShareBackupSourceDto>> AddBackupSource(
        Guid uid, [FromBody] ShareBackupSourceRequest request, CancellationToken ct)
    {
        var shareExists = await storage.Shares.AnyAsync(x => x.UID == uid, ct);
        if (!shareExists)
            return NotFound();

        try
        {
            var source = new ShareBackupSourceEntity(uid, request.AccessMethod, request.BackupUrl, request.Priority);
            await storage.ShareBackupSources.AddAsync(source, ct);
            await storage.SaveChangesAsync(ct);
            return CreatedAtAction(nameof(GetById), new { uid }, ToDto(source));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{uid:guid}/backup-sources/{sourceId:guid}"), Authorize]
    public async Task<ActionResult<ShareBackupSourceDto>> UpdateBackupSource(
        Guid uid, Guid sourceId, [FromBody] ShareBackupSourceRequest request, CancellationToken ct)
    {
        var source = await storage.ShareBackupSources
            .SingleOrDefaultAsync(x => x.UID == sourceId && x.ShareId == uid, ct);
        if (source is null)
            return NotFound();

        try
        {
            source.Update(uid, request.AccessMethod, request.BackupUrl, request.Priority);
            await storage.SaveChangesAsync(ct);
            return Ok(ToDto(source));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{uid:guid}/backup-sources/{sourceId:guid}"), Authorize]
    public async Task<IActionResult> DeleteBackupSource(Guid uid, Guid sourceId, CancellationToken ct)
    {
        var source = await storage.ShareBackupSources
            .SingleOrDefaultAsync(x => x.UID == sourceId && x.ShareId == uid, ct);
        if (source is null)
            return NotFound();

        storage.ShareBackupSources.Remove(source);
        await storage.SaveChangesAsync(ct);
        return NoContent();
    }

    private static ShareDto ToDto(ShareEntity entity)
        => new(
            entity.UID, entity.Title, entity.Creator, entity.ContentType, entity.Platform,
            entity.OriginalUrl, entity.SharedAt, entity.PublishedAt, entity.Description,
            entity.CoverUrl, entity.CoverSourceUrl, entity.CoverUpdatedAt,
            entity.CreatedAt, entity.UpdatedAt,
            entity.BackupSources.OrderBy(x => x.Priority).ThenBy(x => x.CreatedAt).Select(ToDto).ToArray());

    private static ShareBackupSourceDto ToDto(ShareBackupSourceEntity source)
        => new(source.UID, source.ShareId, source.AccessMethod, source.BackupUrl,
            source.Priority, source.CreatedAt, source.UpdatedAt);
}

public sealed record CreateShareRequest(
    [Required, StringLength(300)] string Title,
    [Required, StringLength(2048)] string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    [StringLength(160)] string? Creator = null,
    string? Description = null,
    DateTimeOffset? PublishedAt = null,
    DateTimeOffset? SharedAt = null,
    string? CoverUrl = null,
    string? CoverSourceUrl = null,
    IReadOnlyList<ShareBackupSourceRequest>? BackupSources = null);

public sealed record UpdateShareRequest(
    [Required, StringLength(300)] string Title,
    [Required, StringLength(2048)] string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    [StringLength(160)] string? Creator = null,
    string? Description = null,
    DateTimeOffset? PublishedAt = null,
    DateTimeOffset? SharedAt = null,
    string? CoverUrl = null,
    string? CoverSourceUrl = null);

public sealed record ShareBackupSourceRequest(
    ShareBackupAccessMethod AccessMethod,
    [Required, StringLength(2048)] string BackupUrl,
    [Range(0, int.MaxValue)] int Priority = 0);

public sealed record ShareDto(
    Guid Uid,
    string Title,
    string? Creator,
    ShareContentType ContentType,
    SharePlatform Platform,
    string OriginalUrl,
    DateTimeOffset SharedAt,
    DateTimeOffset? PublishedAt,
    string? Description,
    string? CoverUrl,
    string? CoverSourceUrl,
    DateTimeOffset? CoverUpdatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ShareBackupSourceDto> BackupSources);

public sealed record ShareBackupSourceDto(
    Guid Uid,
    Guid ShareId,
    ShareBackupAccessMethod AccessMethod,
    string BackupUrl,
    int Priority,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

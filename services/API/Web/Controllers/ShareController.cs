using AqLife.Application.Share;
using AqLife.Application.Abstractions.Contracts.Share;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AqLife.Domain.Entities.Share;

namespace AqLife.Web.Controllers;

[ApiController, Route("[controller]")]
public sealed class ShareController(IMediator mediator) : ControllerBase
{
    [HttpPost("resolve-url"), Authorize]
    public async Task<ActionResult<ShareMetadataPreview>> ResolveUrl(
        [FromBody] ResolveShareUrlRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await mediator.Send(new ResolveShareUrlQuery(request.Url), ct));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet, AllowAnonymous]
    public async Task<IReadOnlyList<ShareDto>> Search(
        [FromQuery] ShareContentType? contentType,
        [FromQuery] SharePlatform? platform,
        [FromQuery] string? keyword,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 30,
        CancellationToken ct = default)
        => await mediator.Send(new SearchSharesQuery(contentType, platform, keyword, skip, take), ct);

    [HttpGet("{uid:guid}"), AllowAnonymous]
    public async Task<ActionResult<ShareDto>> GetById(Guid uid, CancellationToken ct)
    {
        var result = await mediator.Send(new GetShareQuery(uid), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost, Authorize]
    public async Task<ActionResult<Guid>> Create([FromBody] CreateShareRequest request, CancellationToken ct)
    {
        try
        {
            var uid = await mediator.Send(new CreateShareCommand(request), ct);
            return CreatedAtAction(nameof(GetById), new { uid }, uid);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{uid:guid}"), Authorize]
    public async Task<ActionResult<Guid>> Update(Guid uid, [FromBody] UpdateShareRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await mediator.Send(new UpdateShareCommand(uid, request), ct));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{uid:guid}"), Authorize]
    public async Task<IActionResult> Delete(Guid uid, CancellationToken ct)
    {
        await mediator.Send(new DeleteShareCommand(uid), ct);
        return NoContent();
    }

    [HttpPost("{uid:guid}/backup-sources"), Authorize]
    public async Task<ActionResult<ShareBackupSourceDto>> AddBackupSource(
        Guid uid, [FromBody] ShareBackupSourceInput request, CancellationToken ct)
    {
        try
        {
            var source = await mediator.Send(new AddShareBackupSourceCommand(uid, request), ct);
            return CreatedAtAction(nameof(GetById), new { uid }, source);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{uid:guid}/backup-sources/{sourceId:guid}"), Authorize]
    public async Task<ActionResult<ShareBackupSourceDto>> UpdateBackupSource(
        Guid uid, Guid sourceId, [FromBody] ShareBackupSourceInput request, CancellationToken ct)
    {
        try
        {
            return Ok(await mediator.Send(new UpdateShareBackupSourceCommand(uid, sourceId, request), ct));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{uid:guid}/backup-sources/{sourceId:guid}"), Authorize]
    public async Task<IActionResult> DeleteBackupSource(Guid uid, Guid sourceId, CancellationToken ct)
    {
        await mediator.Send(new DeleteShareBackupSourceCommand(uid, sourceId), ct);
        return NoContent();
    }
}

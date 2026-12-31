using AqLife.Application.Abstractions.Persistence;
using AqLife.Application.Abstractions.Persistence.Modules;
using AqLife.Domain.Entities.Share;
using AqLife.Shared.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AqLife.Application.Share;

public sealed record SearchSharesQuery(
    ShareContentType? ContentType = null,
    SharePlatform? Platform = null,
    string? Keyword = null,
    int Skip = 0,
    int Take = 30) : IRequest<IReadOnlyList<ShareDto>>;

public sealed record GetShareQuery(Guid Uid) : IRequest<ShareDto?>;
public sealed record CreateShareCommand(CreateShareRequest Request) : IRequest<Guid>;
public sealed record UpdateShareCommand(Guid Uid, UpdateShareRequest Request) : IRequest<Guid>;
public sealed record DeleteShareCommand(Guid Uid) : IRequest<Unit>;
public sealed record AddShareBackupSourceCommand(Guid ShareId, ShareBackupSourceInput Source) : IRequest<ShareBackupSourceDto>;
public sealed record UpdateShareBackupSourceCommand(Guid ShareId, Guid SourceId, ShareBackupSourceInput Source) : IRequest<ShareBackupSourceDto>;
public sealed record DeleteShareBackupSourceCommand(Guid ShareId, Guid SourceId) : IRequest<Unit>;

public sealed class SearchSharesHandler(ISharePersistence persistence)
    : IRequestHandler<SearchSharesQuery, IReadOnlyList<ShareDto>>
{
    public async Task<IReadOnlyList<ShareDto>> Handle(SearchSharesQuery query, CancellationToken ct)
    {
        var source = persistence.Shares.AsNoTracking().Include(x => x.BackupSources).AsQueryable();
        if (query.ContentType.HasValue)
            source = source.Where(x => x.ContentType == query.ContentType.Value);
        if (query.Platform.HasValue)
            source = source.Where(x => x.Platform == query.Platform.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var term = query.Keyword.Trim().ToLower();
            source = source.Where(x => x.Title.ToLower().Contains(term)
                || (x.Creator != null && x.Creator.ToLower().Contains(term))
                || (x.Description != null && x.Description.ToLower().Contains(term))
                || x.OriginalUrl.ToLower().Contains(term));
        }

        var entities = await source.OrderByDescending(x => x.SharedAt)
            .ThenByDescending(x => x.CreatedAt)
            .Skip(Math.Max(0, query.Skip))
            .Take(Math.Clamp(query.Take, 1, 100))
            .ToListAsync(ct);
        return entities.Select(ShareDtoMapper.ToDto).ToArray();
    }
}

public sealed class GetShareHandler(ISharePersistence persistence)
    : IRequestHandler<GetShareQuery, ShareDto?>
{
    public async Task<ShareDto?> Handle(GetShareQuery query, CancellationToken ct)
    {
        var entity = await persistence.Shares.AsNoTracking()
            .Include(x => x.BackupSources)
            .SingleOrDefaultAsync(x => x.UID == query.Uid, ct);
        return entity is null ? null : ShareDtoMapper.ToDto(entity);
    }
}

public sealed class CreateShareHandler(ISharePersistence persistence, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateShareCommand, Guid>
{
    public async Task<Guid> Handle(CreateShareCommand command, CancellationToken ct)
    {
        var request = command.Request;
        var entity = new ShareEntity(request.Title, request.OriginalUrl, request.ContentType,
            request.Platform, request.Creator, request.Description, request.PublishedAt,
            request.CoverUrl, request.CoverSourceUrl);
        if (request.SharedAt.HasValue)
            entity.SetSharedAt(request.SharedAt.Value);

        foreach (var source in request.BackupSources ?? [])
            entity.BackupSources.Add(new ShareBackupSourceEntity(entity.UID,
                source.AccessMethod, source.BackupUrl, source.Priority));

        await persistence.AddShareAsync(entity, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return entity.UID;
    }
}

public sealed class UpdateShareHandler(ISharePersistence persistence, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateShareCommand, Guid>
{
    public async Task<Guid> Handle(UpdateShareCommand command, CancellationToken ct)
    {
        var entity = await persistence.Shares.SingleOrDefaultAsync(x => x.UID == command.Uid, ct)
            ?? throw new ResourceNotFoundException("Share 不存在");
        var request = command.Request;
        entity.UpdateMetadata(request.Title, request.OriginalUrl, request.ContentType,
            request.Platform, request.Creator, request.Description, request.PublishedAt);
        entity.SetCover(request.CoverUrl, request.CoverSourceUrl);
        if (request.SharedAt.HasValue)
            entity.SetSharedAt(request.SharedAt.Value);
        await unitOfWork.SaveChangesAsync(ct);
        return entity.UID;
    }
}

public sealed class DeleteShareHandler(ISharePersistence persistence, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteShareCommand, Unit>
{
    public async Task<Unit> Handle(DeleteShareCommand command, CancellationToken ct)
    {
        var entity = await persistence.Shares.SingleOrDefaultAsync(x => x.UID == command.Uid, ct)
            ?? throw new ResourceNotFoundException("Share 不存在");
        persistence.RemoveShare(entity);
        await unitOfWork.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

public sealed class AddShareBackupSourceHandler(ISharePersistence persistence, IUnitOfWork unitOfWork)
    : IRequestHandler<AddShareBackupSourceCommand, ShareBackupSourceDto>
{
    public async Task<ShareBackupSourceDto> Handle(AddShareBackupSourceCommand command, CancellationToken ct)
    {
        if (!await persistence.Shares.AnyAsync(x => x.UID == command.ShareId, ct))
            throw new ResourceNotFoundException("Share 不存在");
        var input = command.Source;
        var source = new ShareBackupSourceEntity(command.ShareId, input.AccessMethod, input.BackupUrl, input.Priority);
        await persistence.AddBackupSourceAsync(source, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return ShareDtoMapper.ToDto(source);
    }
}

public sealed class UpdateShareBackupSourceHandler(ISharePersistence persistence, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateShareBackupSourceCommand, ShareBackupSourceDto>
{
    public async Task<ShareBackupSourceDto> Handle(UpdateShareBackupSourceCommand command, CancellationToken ct)
    {
        var source = await persistence.BackupSources.SingleOrDefaultAsync(
            x => x.UID == command.SourceId && x.ShareId == command.ShareId, ct)
            ?? throw new ResourceNotFoundException("备用来源不存在");
        var input = command.Source;
        source.Update(command.ShareId, input.AccessMethod, input.BackupUrl, input.Priority);
        await unitOfWork.SaveChangesAsync(ct);
        return ShareDtoMapper.ToDto(source);
    }
}

public sealed class DeleteShareBackupSourceHandler(ISharePersistence persistence, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteShareBackupSourceCommand, Unit>
{
    public async Task<Unit> Handle(DeleteShareBackupSourceCommand command, CancellationToken ct)
    {
        var source = await persistence.BackupSources.SingleOrDefaultAsync(
            x => x.UID == command.SourceId && x.ShareId == command.ShareId, ct)
            ?? throw new ResourceNotFoundException("备用来源不存在");
        persistence.RemoveBackupSource(source);
        await unitOfWork.SaveChangesAsync(ct);
        return Unit.Value;
    }
}

internal static class ShareDtoMapper
{
    public static ShareDto ToDto(ShareEntity entity)
        => new(entity.UID, entity.Title, entity.Creator, entity.ContentType, entity.Platform,
            entity.OriginalUrl, entity.SharedAt, entity.PublishedAt, entity.Description,
            entity.CoverUrl, entity.CoverSourceUrl, entity.CoverUpdatedAt,
            entity.CreatedAt, entity.UpdatedAt,
            entity.BackupSources.OrderBy(x => x.Priority).ThenBy(x => x.CreatedAt)
                .Select(ToDto).ToArray());

    public static ShareBackupSourceDto ToDto(ShareBackupSourceEntity source)
        => new(source.UID, source.ShareId, source.AccessMethod, source.BackupUrl,
            source.Priority, source.CreatedAt, source.UpdatedAt);
}

public static class ShareFeatures
{
    public static IServiceCollection AddShare(this IServiceCollection services) => services;
}

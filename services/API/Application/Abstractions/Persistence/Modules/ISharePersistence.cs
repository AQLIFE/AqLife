using AqLife.Domain.Entities.Share;

namespace AqLife.Application.Abstractions.Persistence.Modules;

public interface ISharePersistence
{
    IQueryable<ShareEntity> Shares { get; }
    IQueryable<ShareBackupSourceEntity> BackupSources { get; }
    Task AddShareAsync(ShareEntity share, CancellationToken cancellationToken = default);
    Task AddBackupSourceAsync(ShareBackupSourceEntity source, CancellationToken cancellationToken = default);
    void RemoveShare(ShareEntity share);
    void RemoveBackupSource(ShareBackupSourceEntity source);
}

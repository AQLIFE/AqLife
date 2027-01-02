namespace AqLife.Application.Abstractions.Contracts.File.Storage;

/// <summary>物理文件存储端口。实现可以是本地文件系统或对象存储。</summary>
public interface IFileStorage
{
    Task SaveAsync(Stream content, string key, CancellationToken ct = default);
    Task<bool> DeleteAsync(string key, CancellationToken ct = default);
    Task<Stream> OpenReadAsync(string key, CancellationToken ct = default);
    Task<FileStorageRangeReadResult> OpenReadRangeAsync(string key, long start, long end, CancellationToken ct = default);

    /// <summary>列出存储桶/存储目录中的全部已完成对象，供只读运维审计使用。</summary>
    Task<IReadOnlyCollection<FileStorageObject>> ListObjectsAsync(CancellationToken ct = default);
}

public sealed record FileStorageObject(string Key, long Size, DateTimeOffset? LastModified);

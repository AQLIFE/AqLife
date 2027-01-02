using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Shared.Options;
using Microsoft.Extensions.Options;

namespace AqLife.Infrastructure.FileStorage
{
    /// <summary>本地文件存储实现，主要用于开发和测试环境。</summary>
    public class LocalFileStorage(IOptions<FilePolicyOption> policy) : IFileStorage
    {
        private string GetPath(string fileName) => Path.Combine(policy.Value.StoragePath, fileName);

        public async Task SaveAsync(Stream content, string fileName, CancellationToken ct)
        {
            string localPath = GetPath(fileName);
            if (!Directory.Exists(policy.Value.StoragePath))
                Directory.CreateDirectory(policy.Value.StoragePath);
            await using var stream = new FileStream(localPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await content.CopyToAsync(stream, ct);
        }

        public Task<bool> DeleteAsync(string fileName, CancellationToken ct)
        {
            string localPath = GetPath(fileName);
            if (!File.Exists(localPath)) return Task.FromResult(false);
            File.Delete(localPath);
            return Task.FromResult(true);
        }

        public Task<Stream> OpenReadAsync(string fileName, CancellationToken ct)
        {
            string localPath = GetPath(fileName);
            if (!File.Exists(localPath)) throw new FileNotFoundException("文件丢失");
            return Task.FromResult<Stream>(new FileStream(localPath, FileMode.Open, FileAccess.Read));
        }

        public Task<FileStorageRangeReadResult> OpenReadRangeAsync(
            string key, long start, long end, CancellationToken ct = default)
        {
            string localPath = GetPath(key);
            if (!File.Exists(localPath)) throw new FileNotFoundException("文件丢失");

            var stream = new FileStream(localPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length <= 0 || start < 0 || end < start || start >= stream.Length)
            {
                stream.Dispose();
                throw new ArgumentOutOfRangeException(nameof(start), "请求的文件字节范围无效。");
            }

            var totalLength = stream.Length;
            end = Math.Min(end, totalLength - 1);
            stream.Position = start;
            return Task.FromResult(new FileStorageRangeReadResult(stream, totalLength, start, end));
        }

        public Task<IReadOnlyCollection<FileStorageObject>> ListObjectsAsync(CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (!Directory.Exists(policy.Value.StoragePath))
                return Task.FromResult<IReadOnlyCollection<FileStorageObject>>([]);

            IReadOnlyCollection<FileStorageObject> objects = Directory
                .EnumerateFiles(policy.Value.StoragePath, "*", SearchOption.TopDirectoryOnly)
                .Select(path =>
                {
                    var info = new FileInfo(path);
                    return new FileStorageObject(info.Name, info.Length, new DateTimeOffset(info.LastWriteTimeUtc));
                })
                .ToArray();

            return Task.FromResult(objects);
        }
    }
}
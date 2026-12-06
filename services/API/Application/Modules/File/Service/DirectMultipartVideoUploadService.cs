using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Application.File;
using AqLife.Application.File.Service;
using AqLife.Shared.Options;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace AqLife.Application.File.Upload;

/// <summary>
/// R2 Multipart sessions are metadata-only on the API side. The configured upload-session
/// directory must be shared by API instances; file bytes never pass through the API.
/// </summary>
public sealed class DirectMultipartVideoUploadService(
    IDirectFileStorage storage,
    IOptions<FilePolicyOption> options) : IDirectMultipartVideoUploadService
{
    private const int MinimumPartSize = 5 * 1024 * 1024;
    private const int DefaultPartSize = 16 * 1024 * 1024;
    private const int MaximumPartSize = 128 * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly FilePolicyOption policy = options.Value;

    private sealed record SessionData(
        Guid UploadId,
        Guid AccountId,
        Guid FileUid,
        string FileName,
        long FileSize,
        Guid CategoryId,
        string StorageKey,
        string MultipartUploadId,
        string ContentType,
        int PartSize,
        int PartCount,
        DateTimeOffset CreatedAt,
        DateTimeOffset ExpiresAt,
        DirectUploadPayload? CompletedPayload);

    private string RootPath => Path.Combine(Path.GetFullPath(policy.StoragePath), ".r2-multipart-uploads");
    private string SessionPath(Guid id) => Path.Combine(RootPath, id.ToString("N"));
    private string MetadataPath(Guid id) => Path.Combine(SessionPath(id), "session.json");

    public async Task<ResumableUploadSession> StartAsync(
        StartVideoUploadRequest request, Guid accountId, CancellationToken ct)
    {
        if (accountId == Guid.Empty)
            throw new UnauthorizedAccessException("当前用户身份无效。");

        var requestedName = request.FileName?.Trim();
        if (string.IsNullOrWhiteSpace(requestedName))
            throw new ArgumentException("视频文件名不能为空。");

        var fileName = Path.GetFileName(requestedName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (!policy.AllowedVideoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("仅允许创建视频文件的断点上传任务。");

        var limit = policy.VideoFileSize;
        if (request.FileSize <= 0 || limit <= 0 || request.FileSize > limit)
            throw new ArgumentOutOfRangeException(nameof(request.FileSize), $"视频大小不得超过 {limit} 字节。");

        var partSize = Math.Clamp(Math.Max(request.ChunkSize, DefaultPartSize), MinimumPartSize, MaximumPartSize);
        var partCount = checked((int)((request.FileSize + partSize - 1) / partSize));
        if (partCount > 10000)
            throw new ArgumentOutOfRangeException(nameof(request.FileSize), "视频过大，分片数量超过 R2 Multipart 上限。");

        var uploadId = Guid.NewGuid();
        var fileUid = Guid.NewGuid();
        var storageKey = fileUid + extension;
        var contentType = extension == ".webm" ? "video/webm" : "video/mp4";
        var multipartUploadId = await storage.CreateMultipartUploadAsync(storageKey, contentType, ct);
        var now = DateTimeOffset.UtcNow;
        var session = new SessionData(
            uploadId, accountId, fileUid, fileName, request.FileSize, request.CategoryId,
            storageKey, multipartUploadId, contentType, partSize, partCount, now,
            now.AddHours(24), null);

        try
        {
            Directory.CreateDirectory(SessionPath(uploadId));
            await WriteSessionAsync(session, ct);
        }
        catch
        {
            await storage.AbortMultipartUploadAsync(storageKey, multipartUploadId, CancellationToken.None);
            if (Directory.Exists(SessionPath(uploadId)))
                Directory.Delete(SessionPath(uploadId), true);
            throw;
        }

        return ToPublicSession(session);
    }

    public async Task<ResumableUploadStatus> GetStatusAsync(Guid id, Guid accountId, CancellationToken ct)
    {
        var session = await ReadSessionAsync(id, accountId, ct);
        if (session.CompletedPayload is not null)
        {
            // CompleteMultipartUpload consumes the R2 uploadId. Keep the session resumable
            // until the metadata pipeline commits, even if the client's completion response
            // was lost and it needs to retry.
            return new ResumableUploadStatus(
                id, session.FileSize, session.CategoryId, session.PartSize, session.PartCount,
                Enumerable.Range(0, session.PartCount).ToArray());
        }

        var parts = await ListPartsAsync(session, ct);
        var uploaded = parts.Select(part => part.PartNumber - 1).Order().ToArray();
        return new ResumableUploadStatus(id, session.FileSize, session.CategoryId,
            session.PartSize, session.PartCount, uploaded);
    }

    public async Task<string> CreatePartUploadUrlAsync(Guid id, int index, Guid accountId, CancellationToken ct)
    {
        var session = await ReadSessionAsync(id, accountId, ct);
        if (session.CompletedPayload is not null)
            throw new InvalidOperationException("该视频上传任务已经完成。");
        if (index < 0 || index >= session.PartCount)
            throw new ArgumentOutOfRangeException(nameof(index), "分片序号无效。");

        return await storage.CreateMultipartPartUploadUrlAsync(
            session.StorageKey, session.MultipartUploadId, index + 1,
            DateTimeOffset.UtcNow.AddMinutes(15), ct);
    }

    public async Task<DirectUploadPayload> CompleteAsync(Guid id, Guid accountId, CancellationToken ct)
    {
        var session = await ReadSessionAsync(id, accountId, ct);
        if (session.CompletedPayload is not null)
            return session.CompletedPayload;

        var parts = (await ListPartsAsync(session, ct))
            .OrderBy(part => part.PartNumber)
            .ToArray();

        if (parts.Length != session.PartCount)
            throw new InvalidOperationException("仍有视频分片未上传，无法完成 Multipart。");

        long totalSize = 0;
        for (var index = 0; index < parts.Length; index++)
        {
            var expectedNumber = index + 1;
            var expectedSize = index == session.PartCount - 1
                ? session.FileSize - (long)session.PartSize * index
                : session.PartSize;

            if (parts[index].PartNumber != expectedNumber
                || parts[index].Size != expectedSize
                || string.IsNullOrWhiteSpace(parts[index].ETag))
                throw new InvalidOperationException($"视频分片 {expectedNumber} 的序号、大小或 ETag 校验失败。");

            if (index != parts.Length - 1 && parts[index].Size < MinimumPartSize)
                throw new InvalidOperationException($"除最后一个分片外，每个分片必须至少为 {MinimumPartSize} 字节。");

            totalSize += parts[index].Size;
        }

        if (totalSize != session.FileSize)
            throw new InvalidOperationException("已上传分片总大小与原始视频大小不一致。");

        await storage.CompleteMultipartUploadAsync(
            session.StorageKey, session.MultipartUploadId,
            parts.Select(part => new DirectMultipartPart(part.PartNumber, part.ETag)).ToArray(), ct);

        var payload = new DirectUploadPayload(
            session.AccountId, session.FileUid, session.StorageKey, session.FileName,
            session.FileSize, session.CategoryId, false, null, session.ContentType);

        // Persist completion before handing off to the file metadata pipeline so a client retry
        // after a transient API failure can safely retry the same file UID.
        await WriteSessionAsync(session with { CompletedPayload = payload }, ct);
        return payload;
    }

    public async Task AbortAsync(Guid id, Guid accountId, CancellationToken ct)
    {
        var session = await ReadSessionAsync(id, accountId, ct);
        if (session.CompletedPayload is null)
            await storage.AbortMultipartUploadAsync(session.StorageKey, session.MultipartUploadId, ct);
        await DeleteSessionAsync(id);
    }

    public Task DeleteSessionAsync(Guid id)
    {
        var path = SessionPath(id);
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
        return Task.CompletedTask;
    }

    private async Task<IReadOnlyCollection<DirectMultipartPartInfo>> ListPartsAsync(SessionData session, CancellationToken ct)
        => await storage.ListMultipartPartsAsync(session.StorageKey, session.MultipartUploadId, ct)
            ?? Array.Empty<DirectMultipartPartInfo>();

    private async Task<SessionData> ReadSessionAsync(Guid id, Guid accountId, CancellationToken ct)
    {
        if (id == Guid.Empty || accountId == Guid.Empty)
            throw new UnauthorizedAccessException("无效的视频上传任务。");

        var path = MetadataPath(id);
        if (!System.IO.File.Exists(path))
            throw new FileNotFoundException("视频上传任务不存在或已过期。");

        await using var stream = System.IO.File.OpenRead(path);
        var session = await JsonSerializer.DeserializeAsync<SessionData>(stream, JsonOptions, ct)
            ?? throw new InvalidDataException("视频上传任务元数据损坏。");

        if (session.AccountId != accountId)
            throw new UnauthorizedAccessException("当前账号无权访问该视频上传任务。");

        if (session.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            if (session.CompletedPayload is null)
                await storage.AbortMultipartUploadAsync(session.StorageKey, session.MultipartUploadId, ct);
            await DeleteSessionAsync(id);
            throw new FileNotFoundException("视频上传任务已过期，请重新上传。");
        }

        return session;
    }

    private async Task WriteSessionAsync(SessionData session, CancellationToken ct)
    {
        var temporaryPath = MetadataPath(session.UploadId) + ".tmp";
        await System.IO.File.WriteAllTextAsync(temporaryPath, JsonSerializer.Serialize(session, JsonOptions), ct);
        System.IO.File.Move(temporaryPath, MetadataPath(session.UploadId), overwrite: true);
    }

    private static ResumableUploadSession ToPublicSession(SessionData session)
        => new(session.UploadId, session.FileName, session.FileSize, session.CategoryId,
            session.PartSize, session.PartCount, session.CreatedAt);
}

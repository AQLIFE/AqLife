using AqLife.Application.File;
using AqLife.Application.File.Service;

namespace AqLife.Application.File.Upload;

public interface IDirectMultipartVideoUploadService
{
    Task<ResumableUploadSession> StartAsync(StartVideoUploadRequest request, Guid accountId, CancellationToken ct);
    Task<ResumableUploadStatus> GetStatusAsync(Guid id, Guid accountId, CancellationToken ct);
    Task<string> CreatePartUploadUrlAsync(Guid id, int index, Guid accountId, CancellationToken ct);
    Task<DirectUploadPayload> CompleteAsync(Guid id, Guid accountId, CancellationToken ct);
    Task AbortAsync(Guid id, Guid accountId, CancellationToken ct);
    Task DeleteSessionAsync(Guid id);
}

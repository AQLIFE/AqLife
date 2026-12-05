namespace AqLife.Application.File;

public sealed record DirectUploadIntentRequest(
    string FileName,
    long FileSize,
    Guid? CategoryId = null,
    bool IsTemplate = false,
    DateTimeOffset? ScheduledTime = null);

public sealed record DirectUploadIntentDto(
    Guid Uid,
    string UploadUrl,
    string UploadToken,
    DateTimeOffset ExpiresAt,
    string ContentType,
    string StorageKey);

public sealed record CompleteDirectUploadRequest(string UploadToken);

internal sealed record DirectUploadPayload(
    Guid AccountId,
    Guid Uid,
    string StorageKey,
    string FileName,
    long FileSize,
    Guid CategoryId,
    bool IsTemplate,
    DateTimeOffset? ScheduledTime,
    string ContentType);

public sealed record CompleteDirectUploadCommand(string UploadToken, Guid AccountId)
    : AqLife.Application.Abstractions.Commands.ICreateCommand<Guid>;

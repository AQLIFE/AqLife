namespace AqLife.Application.File;

/// <summary>Short-lived direct object-storage access information.</summary>
public sealed record FileAccessUrlDto(
    string Url,
    DateTimeOffset ExpiresAt,
    string ContentType,
    string FileName);

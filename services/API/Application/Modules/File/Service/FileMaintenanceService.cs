using AqLife.Application.Abstractions.Contracts.File;
using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Application.Abstractions.Persistence.Modules;
using AqLife.Shared.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Text.RegularExpressions;

namespace AqLife.Application.File.Service;

public sealed record StorageOrphanObjectDto(string Key, long Size, DateTimeOffset? LastModified, bool IsRecentUpload, string? PreviewUrl = null);
public sealed record StorageOrphanReportDto(
    DateTimeOffset ScannedAt, int StorageObjectCount, int DatabaseFileCount, int OrphanCount,
    IReadOnlyCollection<StorageOrphanObjectDto> Orphans);
public sealed record BlogMediaReferenceDto(
    Guid BlogUid, string BlogTitle, string MediaType, string SourceUrl, Guid? FileUid, bool IsRegisteredFile, string? PreviewUrl = null);
public sealed record BlogMediaScanErrorDto(Guid BlogUid, string BlogTitle, string Message);
public sealed record BlogMediaScanReportDto(
    DateTimeOffset ScannedAt, int BlogCount, int ReferenceCount,
    IReadOnlyCollection<BlogMediaReferenceDto> References,
    IReadOnlyCollection<BlogMediaScanErrorDto> Errors);
public sealed record UnreferencedFileDto(
    Guid Uid, string FileName, string Extension, long Size, DateTimeOffset UploadTime, string? PreviewUrl = null);
public sealed record UnreferencedFileReportDto(
    DateTimeOffset ScannedAt, int FileCount, int BlogCount,
    int ExcludedByBlogReferenceCount, int ExcludedByFavoriteReferenceCount,
    IReadOnlyCollection<UnreferencedFileDto> Files, IReadOnlyCollection<BlogMediaScanErrorDto> Errors);
public sealed record DeleteUnreferencedFilesRequest(IReadOnlyCollection<Guid> FileUids);
public sealed record DeleteUnreferencedFileItemResult(Guid FileUid, bool Deleted, string? Error);
public sealed record DeleteUnreferencedFilesResult(
    int RequestedCount, int DeletedCount, IReadOnlyCollection<DeleteUnreferencedFileItemResult> Results);
public sealed record DeleteOrphanObjectsRequest(IReadOnlyCollection<string> Keys);
public sealed record DeleteOrphanObjectItemResult(string Key, bool Deleted, string? Error);
public sealed record DeleteOrphanObjectsResult(
    int RequestedCount, int DeletedCount, IReadOnlyCollection<DeleteOrphanObjectItemResult> Results);

/// <summary>Read-only maintenance scans. These operations never delete or modify storage objects.</summary>
public sealed class FileMaintenanceService(
    IFilePersistence persistence,
    IFavoritePersistence favoritePersistence,
    IAccountPersistence accountPersistence,
    IFileStorage fileStorage,
    IDirectFileStorage directFileStorage,
    IOptions<FilePolicyOption> filePolicy)
{
    private static readonly TimeSpan RecentUploadWindow = TimeSpan.FromMinutes(30);
    private Task<HashSet<Guid>>? _blogReferencedFileIdsTask;
    private static readonly Regex MarkdownImage = new(@"!\[[^\]]*\]\(\s*<?(?<url>[^)\s>]+)>?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex MarkdownLink = new(@"(?<!!)\[[^\]]*\]\(\s*<?(?<url>[^)\s>]+)>?", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlImage = new(@"<img\b[^>]*?\bsrc\s*=\s*[""'](?<url>[^""']+)[""']", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlVideo = new(@"<(?:video|source)\b[^>]*?\bsrc\s*=\s*[""'](?<url>[^""']+)[""']", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlVideoPoster = new(@"<video\b[^>]*?\bposter\s*=\s*[""'](?<url>[^""']+)[""']", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlFrame = new(@"<iframe\b[^>]*?\bsrc\s*=\s*[""'](?<url>[^""']+)[""']", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex HtmlLink = new(@"<a\b[^>]*?\bhref\s*=\s*[""'](?<url>[^""']+)[""']", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".png", ".jpg", ".jpeg", ".gif", ".webp", ".avif", ".svg", ".bmp", ".ico", ".tif", ".tiff" };
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".m4v", ".webm", ".mov", ".mkv", ".avi", ".ogv", ".mpeg", ".mpg", ".3gp" };

    public async Task<StorageOrphanReportDto> FindOrphanedObjectsAsync(CancellationToken cancellationToken = default)
    {
        var databaseKeys = await persistence.Files
            .Select(file => new { file.UID, file.Extension })
            .ToListAsync(cancellationToken);
        var registeredKeys = databaseKeys.Select(file => file.UID + file.Extension).ToHashSet(StringComparer.Ordinal);
        var objects = await fileStorage.ListObjectsAsync(cancellationToken);
        var scannedAt = DateTimeOffset.UtcNow;
        var orphanObjects = objects
            .Where(item => !registeredKeys.Contains(item.Key))
            .OrderBy(item => item.Key, StringComparer.Ordinal)
            .ToArray();
        var orphans = new List<StorageOrphanObjectDto>(orphanObjects.Length);

        foreach (var item in orphanObjects)
        {
            var extension = Path.GetExtension(item.Key);
            var previewUrl = ImageExtensions.Contains(extension)
                ? await directFileStorage.CreateReadUrlAsync(
                    item.Key, scannedAt.AddMinutes(30), GetImageContentType(extension),
                    Path.GetFileName(item.Key), download: false, cancellationToken)
                : null;
            orphans.Add(new StorageOrphanObjectDto(
                item.Key, item.Size, item.LastModified,
                item.LastModified is DateTimeOffset modifiedAt && scannedAt - modifiedAt < RecentUploadWindow,
                previewUrl));
        }

        return new StorageOrphanReportDto(scannedAt, objects.Count, databaseKeys.Count, orphans.Count, orphans);
    }

    /// <summary>
    /// Lists registered files that are not referenced by any blog or favorite media item.
    /// If any blog cannot be scanned, returns no candidates so an incomplete scan cannot authorize cleanup.
    /// </summary>
    public async Task<UnreferencedFileReportDto> FindUnreferencedFilesAsync(CancellationToken cancellationToken = default)
    {
        var blogReport = await ScanBlogMediaAsync(cancellationToken);
        var allFiles = await persistence.Files
            .Select(file => new
            {
                file.UID,
                file.FileName,
                file.Extension,
                file.FileSize,
                file.UploadTime
            })
            .ToListAsync(cancellationToken);

        var blogReferencedIds = blogReport.References
            .Where(reference => reference.IsRegisteredFile && reference.FileUid.HasValue)
            .Select(reference => reference.FileUid!.Value)
            .ToHashSet();
        var favoriteReferencedIds = (await favoritePersistence.FavoriteItems
            .SelectMany(item => item.Media)
            .Select(media => media.FileId)
            .Distinct()
            .ToListAsync(cancellationToken))
            .ToHashSet();

        // Account-owned assets must never appear as cleanup candidates.
        // Keep this in sync with AccountFileReferenceProvider: avatars and subscription icons.
        var accountAvatarIds = await accountPersistence.Accounts
            .Where(account => account.Avatar != Guid.Empty)
            .Select(account => account.Avatar)
            .Distinct()
            .ToListAsync(cancellationToken);
        var accountSubscriptionIconIds = await accountPersistence.Accounts
            .SelectMany(account => account.Subscriptions)
            .Where(subscription => subscription.SubscriptionIcon != Guid.Empty)
            .Select(subscription => subscription.SubscriptionIcon)
            .Distinct()
            .ToListAsync(cancellationToken);
        var accountReferencedIds = accountAvatarIds
            .Concat(accountSubscriptionIconIds)
            .ToHashSet();

        var candidates = allFiles
            .Where(file => !IsBlogDocumentExtension(file.Extension)
                && !blogReferencedIds.Contains(file.UID)
                && !favoriteReferencedIds.Contains(file.UID)
                && !accountReferencedIds.Contains(file.UID))
            .OrderByDescending(file => file.UploadTime)
            .ToArray();

        var files = new List<UnreferencedFileDto>(blogReport.Errors.Count == 0 ? candidates.Length : 0);
        if (blogReport.Errors.Count == 0)
        {
            foreach (var file in candidates)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string? previewUrl = null;
                if (ImageExtensions.Contains(file.Extension))
                {
                    previewUrl = await directFileStorage.CreateReadUrlAsync(
                        file.UID + file.Extension, DateTimeOffset.UtcNow.AddMinutes(30),
                        GetImageContentType(file.Extension), file.FileName + file.Extension,
                        download: false, cancellationToken);
                }

                files.Add(new UnreferencedFileDto(
                    file.UID, file.FileName, file.Extension, checked((long)file.FileSize),
                    file.UploadTime, previewUrl));
            }
        }

        return new UnreferencedFileReportDto(
            DateTimeOffset.UtcNow,
            blogReport.Errors.Count == 0 ? files.Count : 0,
            blogReport.BlogCount,
            blogReferencedIds.Count,
            favoriteReferencedIds.Count,
            files,
            blogReport.Errors);
    }

    /// <summary>Deletes only storage objects that still have no corresponding database file record.</summary>
    public async Task<DeleteOrphanObjectsResult> DeleteOrphanedObjectsAsync(
        IReadOnlyCollection<string> requestedKeys, CancellationToken cancellationToken = default)
    {
        var databaseKeys = await persistence.Files
            .Select(file => new { file.UID, file.Extension })
            .ToListAsync(cancellationToken);
        var registeredKeys = databaseKeys
            .Select(file => file.UID + file.Extension)
            .ToHashSet(StringComparer.Ordinal);
        var existingStorageKeys = (await fileStorage.ListObjectsAsync(cancellationToken))
            .Select(item => item.Key)
            .ToHashSet(StringComparer.Ordinal);
        var results = new List<DeleteOrphanObjectItemResult>(requestedKeys.Count);

        foreach (var key in requestedKeys.Distinct(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(key))
            {
                results.Add(new DeleteOrphanObjectItemResult(key, false, "对象 Key 不能为空。"));
                continue;
            }

            if (registeredKeys.Contains(key))
            {
                results.Add(new DeleteOrphanObjectItemResult(key, false, "该对象已存在数据库文件记录，拒绝删除。"));
                continue;
            }

            if (!existingStorageKeys.Contains(key))
            {
                results.Add(new DeleteOrphanObjectItemResult(key, false, "对象不在当前存储扫描结果中，拒绝删除。"));
                continue;
            }

            try
            {
                var deleted = await fileStorage.DeleteAsync(key, cancellationToken);
                results.Add(new DeleteOrphanObjectItemResult(
                    key, deleted, deleted ? null : "存储对象不存在或删除未生效。"));
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                results.Add(new DeleteOrphanObjectItemResult(key, false, exception.Message));
            }
        }

        return new DeleteOrphanObjectsResult(
            results.Count, results.Count(result => result.Deleted), results);
    }

    /// <summary>Manually scans every non-template blog and extracts image/video/blog references from Markdown and HTML.</summary>
    public async Task<BlogMediaScanReportDto> ScanBlogMediaAsync(CancellationToken cancellationToken = default)
    {
        var blogs = await persistence.Files
            .Where(file => !file.IsTemplate && filePolicy.Value.AllowedBlogExtensions.Contains(file.Extension))
            .Select(file => new BlogScanSource(file.UID, file.FileName, file.Extension))
            .ToListAsync(cancellationToken);
        var registeredFiles = await persistence.Files
            .Select(file => new { file.UID, file.Extension })
            .ToDictionaryAsync(file => file.UID, file => file.Extension, cancellationToken);

        var references = new List<BlogMediaReferenceDto>();
        var errors = new List<BlogMediaScanErrorDto>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var blog in blogs)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var storageKey = blog.Uid + blog.Extension;
                await using var stream = await fileStorage.OpenReadAsync(storageKey, cancellationToken);
                using var reader = new StreamReader(stream);
                var markdown = await reader.ReadToEndAsync(cancellationToken);

                var extracted = new List<(string MediaType, string Url)>();
                foreach (Match match in MarkdownImage.Matches(markdown))
                {
                    var sourceUrl = NormalizeSource(match.Groups["url"].Value);
                    if (!string.IsNullOrWhiteSpace(sourceUrl))
                        extracted.Add((GetMediaTypeFromSource(sourceUrl, registeredFiles) ?? "Image", sourceUrl));
                }

                AddMatches(extracted, HtmlImage, markdown, "Image");
                AddMatches(extracted, HtmlVideo, markdown, "Video");
                AddMatches(extracted, HtmlVideoPoster, markdown, "Image");
                AddMatches(extracted, HtmlFrame, markdown, "Video");

                foreach (var linkRegex in new[] { MarkdownLink, HtmlLink })
                {
                    foreach (Match match in linkRegex.Matches(markdown))
                    {
                        var sourceUrl = NormalizeSource(match.Groups["url"].Value);
                        var mediaType = GetMediaTypeFromSource(sourceUrl, registeredFiles);
                        if (mediaType is not null)
                            extracted.Add((mediaType, sourceUrl));
                    }
                }

                foreach (var (mediaType, sourceUrl) in extracted)
                {
                    if (string.IsNullOrWhiteSpace(sourceUrl)
                        || sourceUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                        || sourceUrl.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                        continue;

                    if (!seen.Add($"{blog.Uid:D}|{mediaType}|{sourceUrl}"))
                        continue;

                    var fileUid = TryGetFileUid(sourceUrl);
                    var isRegisteredFile = fileUid is Guid id && registeredFiles.TryGetValue(id, out _);
                    string? previewUrl = null;
                    if (mediaType.Equals("Image", StringComparison.OrdinalIgnoreCase)
                        && fileUid is Guid imageUid
                        && registeredFiles.TryGetValue(imageUid, out var imageExtension)
                        && ImageExtensions.Contains(imageExtension))
                    {
                        previewUrl = await directFileStorage.CreateReadUrlAsync(
                            imageUid + imageExtension, DateTimeOffset.UtcNow.AddMinutes(30),
                            GetImageContentType(imageExtension), imageUid + imageExtension,
                            download: false, cancellationToken);
                    }

                    references.Add(new BlogMediaReferenceDto(
                        blog.Uid, blog.FileName + blog.Extension, mediaType, sourceUrl, fileUid,
                        isRegisteredFile, previewUrl));
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                errors.Add(new BlogMediaScanErrorDto(blog.Uid, blog.FileName + blog.Extension, exception.Message));
            }
        }

        return new BlogMediaScanReportDto(
            DateTimeOffset.UtcNow, blogs.Count, references.Count, references, errors);
    }

    /// <summary>
    /// Checks Markdown references before deleting a media file. If any blog cannot be read,
    /// the check fails closed so an unavailable article cannot cause a live asset to be removed.
    /// </summary>
    public async Task<bool> IsReferencedByBlogAsync(Guid fileUid, CancellationToken cancellationToken = default)
    {
        var extension = await persistence.Files
            .Where(file => file.UID == fileUid)
            .Select(file => file.Extension)
            .FirstOrDefaultAsync(cancellationToken);

        if (extension is null || (!ImageExtensions.Contains(extension) && !VideoExtensions.Contains(extension)))
            return false;

        var referencedIds = await (_blogReferencedFileIdsTask ??= LoadBlogReferencedFileIdsAsync(cancellationToken))
            .WaitAsync(cancellationToken);
        return referencedIds.Contains(fileUid);
    }

    private async Task<HashSet<Guid>> LoadBlogReferencedFileIdsAsync(CancellationToken cancellationToken)
    {
        var report = await ScanBlogMediaAsync(cancellationToken);
        if (report.Errors.Count > 0)
            throw new InvalidOperationException("无法完整读取所有博文，已暂缓删除媒体文件以避免破坏现有引用。");

        return report.References
            .Where(reference => reference.FileUid.HasValue && reference.IsRegisteredFile)
            .Select(reference => reference.FileUid!.Value)
            .ToHashSet();
    }

    private static bool IsBlogDocumentExtension(string? extension)
        => extension is not null
            && (extension.Equals(".md", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".markdown", StringComparison.OrdinalIgnoreCase));

    private static string GetImageContentType(string extension)
        => extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".avif" => "image/avif",
            ".svg" => "image/svg+xml",
            ".bmp" => "image/bmp",
            ".ico" => "image/x-icon",
            ".tif" or ".tiff" => "image/tiff",
            _ => "application/octet-stream"
        };

    private static void AddMatches(ICollection<(string MediaType, string Url)> output, Regex regex, string content, string mediaType)
    {
        foreach (Match match in regex.Matches(content))
        {
            var sourceUrl = NormalizeSource(match.Groups["url"].Value);
            if (!string.IsNullOrWhiteSpace(sourceUrl))
                output.Add((mediaType, sourceUrl));
        }
    }

    private static string NormalizeSource(string source)
        => source.Trim().Trim('<', '>').Replace("&amp;", "&", StringComparison.OrdinalIgnoreCase);

    private static string? GetMediaTypeFromSource(string source, IReadOnlyDictionary<Guid, string> registeredFiles)
    {
        var fileUid = TryGetFileUid(source);
        if (fileUid is Guid id && registeredFiles.TryGetValue(id, out var registeredExtension))
        {
            return IsBlogDocumentExtension(registeredExtension)
                ? "Blog"
                : GetMediaTypeFromExtension(registeredExtension) ?? "File";
        }

        return GetMediaTypeFromExtension(source);
    }

    private static string? GetMediaTypeFromExtension(string source)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri)
            && !Uri.TryCreate(new Uri("https://aqlife.invalid/"), source, out uri))
            return null;
        var extension = Path.GetExtension(Uri.UnescapeDataString(uri.AbsolutePath));
        if (VideoExtensions.Contains(extension)) return "Video";
        if (ImageExtensions.Contains(extension)) return "Image";
        return null;
    }

    private static Guid? TryGetFileUid(string source)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out var uri)
            && !Uri.TryCreate(new Uri("https://aqlife.invalid/"), source, out uri))
            return null;

        foreach (var item in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = item.Split('=', 2);
            if (pair.Length == 2
                && (Uri.UnescapeDataString(pair[0]).Equals("uid", StringComparison.OrdinalIgnoreCase)
                    || Uri.UnescapeDataString(pair[0]).Equals("fileId", StringComparison.OrdinalIgnoreCase))
                && Guid.TryParse(Uri.UnescapeDataString(pair[1]), out var queryUid))
                return queryUid;
        }

        foreach (var segment in uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Reverse())
        {
            var candidate = Path.GetFileNameWithoutExtension(Uri.UnescapeDataString(segment));
            if (Guid.TryParse(candidate, out var pathUid))
                return pathUid;
        }
        return null;
    }

    private sealed record BlogScanSource(Guid Uid, string FileName, string Extension);
}


/// <summary>Protects media files referenced by Markdown or HTML inside blog articles.</summary>
public sealed class BlogMediaFileReferenceProvider(FileMaintenanceService maintenanceService) : IFileReferenceProvider
{
    public Task<bool> IsReferencedAsync(Guid fileId, CancellationToken cancellationToken = default)
        => maintenanceService.IsReferencedByBlogAsync(fileId, cancellationToken);
}

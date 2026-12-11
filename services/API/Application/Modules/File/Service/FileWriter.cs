using AqLife.Application.Abstractions.Mapping;
using AqLife.Application.Abstractions.Persistence.Modules;
using AqLife.Application.File;
using AqLife.Domain.Entities.File;
using AqLife.Shared.Tools;
using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using AqLife.Shared.Options;

namespace AqLife.Application.File.Service
{
    /// <summary>
    /// 同时写入数据库和物理文件存储；如果写入失败，则回滚物理文件存储。
    /// </summary>
    public class FileWriter(
        IFilePersistence persistence,
        Abstractions.Contracts.File.Storage.IFileStorage fileStorage,
        UploadContext uploadContext,
        Abstractions.Contracts.File.Storage.IDirectFileStorage directFileStorage,
        ICreateMapper<FileMetaEntity, CreateFileCommand> fileMapper,
        IOptions<FilePolicyOption> filePolicy)
    {
        public async Task<Guid> WriteDirectAsync(DirectUploadPayload payload, CancellationToken ct)
        {
            // Completion tokens may be retried after a network timeout. If this UID has already
            // been committed, return it without treating its object as a duplicate to delete.
            var completed = await persistence.FindAsync(payload.Uid, ct);
            if (completed is not null)
                return completed.UID;

            var metadata = await directFileStorage.GetMetadataAsync(payload.StorageKey, ct);

            if (metadata.ContentLength != payload.FileSize
                || (!string.IsNullOrWhiteSpace(metadata.ContentType)
                    && !string.Equals(metadata.ContentType, payload.ContentType, StringComparison.OrdinalIgnoreCase)))
                throw new AqLife.Shared.Exceptions.RequestCheckException("R2 对象元数据与上传授权不匹配。");

            uploadContext.SavePath.Add(payload.StorageKey);
            await using var stream = await fileStorage.OpenReadAsync(payload.StorageKey, ct);
            using var sha256 = SHA256.Create();
            var hashBytes = await sha256.ComputeHashAsync(stream, ct);
            var hash = Convert.ToHexString(hashBytes).ToLowerInvariant();

            var existingFiles = await persistence.FindExistingFilesAsync([hash], payload.IsTemplate, ct);
            if (existingFiles.TryGetValue(hash, out var existingId))
            {
                await fileStorage.DeleteAsync(payload.StorageKey, ct);
                uploadContext.SavePath.Remove(payload.StorageKey);
                return existingId;
            }

            var meta = new FileMetaEntity(payload.Uid, payload.FileName, payload.FileSize, payload.CategoryId, payload.IsTemplate)
                .UpdateHash(hash);

            if (payload.ScheduledTime is DateTimeOffset scheduledTime)
                meta.PublishMeta.Schedule(scheduledTime);
            else if (ShouldPublishImmediately(meta.Extension, payload.ContentType, payload.IsTemplate))
                meta.PublishMeta.Publish();

            await persistence.AddFileAsync(meta, ct);
            return meta.UID;
        }

        public async Task<List<Guid>> WriteAsync(UploadFilesCommand command, CancellationToken ct)
        {
            if (command.Files.Length == 0) return [];

            List<Guid> result = [];
            try
            {
                foreach (var file in command.Files)
                {
                    CreateFileCommand fileCommand = new CreateFileCommand(
                        file,
                        command.categoryId,
                        null,
                        DateTimeOffset.UtcNow.AddDays(7));

                    Guid metaId = await WriteAsync(fileCommand, ct);
                    result.Add(metaId);
                }

                return result;
            }
            catch
            {
                await RollbackPhysicalFilesAsync(uploadContext.SavePath, ct);
                throw;
            }
        }

        public async Task<Guid> WriteAsync(CreateFileCommand command, CancellationToken ct)
        {
            var hash = await uploadContext.GetOrAddFileHashAsync(command.File, ct);
            var existingFiles = await persistence.FindExistingFilesAsync(
                uploadContext.FileHashes.Values,
                command.IsTemplate,
                ct);

            if (existingFiles.TryGetValue(hash, out var existingId))
                return existingId;

            FileMetaEntity meta = fileMapper.ToEntity(command)
                .UpdateHash(hash)
                .SetCategory(command.CategoryId);

            if (command.ScheduledTime is DateTimeOffset offset)
                meta.PublishMeta.Schedule(offset);
            else if (ShouldPublishImmediately(meta.Extension, null, command.IsTemplate))
                meta.PublishMeta.Publish();

            await persistence.AddFileAsync(meta, ct);
            uploadContext.SavePath.Add(meta.StorageKey);

            await using var content = command.File.OpenReadStream();
            await fileStorage.SaveAsync(content, meta.StorageKey, ct);
            return meta.UID;
        }

        private bool ShouldPublishImmediately(string extension, string? contentType, bool isTemplate)
        {
            // Keep the existing publication behavior for images and templates.
            if (isTemplate
                || contentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true
                || filePolicy.Value.AllowedImageExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                return true;

            // Blogs and videos are uploaded as drafts unless an explicit schedule was supplied.
            if (contentType?.StartsWith("video/", StringComparison.OrdinalIgnoreCase) == true
                || filePolicy.Value.AllowedBlogExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
                || filePolicy.Value.AllowedVideoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                return false;

            // Preserve the previous default for other supported file types.
            return true;
        }

        private async Task RollbackPhysicalFilesAsync(HashSet<string> savedPaths, CancellationToken ct)
        {
            foreach (var path in savedPaths)
                await fileStorage.DeleteAsync(path, ct);
        }
    }
}

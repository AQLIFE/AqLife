using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Application.Abstractions.Search;
using AqLife.Application.File;
using AqLife.Domain.Entities.File;
using AqLife.Shared.Exceptions;
using AqLife.Shared.Options;
using Microsoft.AspNetCore.StaticFiles;

namespace AqLife.Application.File.Service
{
    public class FileReader(FileExtensionContentTypeProvider extProvider, ISearch<FileQuery, PageResult<FileDto>, FileMetaEntity> fileSearch, IFileStorage fileStorage, IDirectFileStorage directFileStorage)
    {
        private string GetFileMimeType(string filename)
        {
            if (extProvider.TryGetContentType(filename, out var contentType))
                return contentType;
            throw new FileValidationException("您请求的数据存在异常,已被拦截,若有疑问,请联系管理员");
        }
        /// <summary>
        /// 读取文件流,但可根据 scope 参数来判断 读取范围
        /// </summary>
        /// <param name="id"></param>
        /// <param name="isTemplate"></param>
        /// <param name="ct"></param>
        /// <returns></returns>
        /// <exception cref="ResourceNotFoundException"></exception>
        public async Task EnsureReadableAsync(Guid id, FileScope scope, CancellationToken ct = default)
        {
            var fileInfo = (await fileSearch.SearchAsync(
                query: new FileQuery(UID: id, Scope: scope), ct)).FirstOrDefault();
            if (fileInfo is null)
                throw new ResourceNotFoundException("不存在文件记录");
        }

        public async Task<FileDownloadModel> ReadAsync(Guid id, FileScope scope = FileScope.Default, CancellationToken ct = default)
        {
            FileMetaEntity fileInfo = (await fileSearch.SearchAsync(query: new FileQuery(UID: id, Scope: scope), ct)).FirstOrDefault() ?? throw new ResourceNotFoundException("不存在文件记录");
            Stream stream = await fileStorage.OpenReadAsync(fileInfo.StorageKey, ct);
            var contentType = GetFileMimeType(fileInfo.StorageKey);
            return new FileDownloadModel(stream, contentType, fileInfo.FileName);
        }


        public async Task<(string ContentType, FileStorageRangeReadResult Range)> ReadRangeAsync(
            Guid id,
            FileScope scope,
            long start,
            long end,
            CancellationToken ct = default)
        {
            FileMetaEntity fileInfo = (await fileSearch.SearchAsync(
                query: new FileQuery(UID: id, Scope: scope), ct)).FirstOrDefault()
                ?? throw new ResourceNotFoundException("不存在文件记录");

            var range = await fileStorage.OpenReadRangeAsync(fileInfo.StorageKey, start, end, ct);
            return (GetFileMimeType(fileInfo.StorageKey), range);
        }

        /// <summary>
        /// Verifies the caller's existing FileScope visibility and returns a short-lived R2 URL.
        /// The API authorizes the request; the browser transfers the file bytes directly with R2.
        /// </summary>
        public async Task<FileAccessUrlDto> CreateAccessUrlAsync(
            Guid id,
            FileScope scope,
            bool download,
            CancellationToken ct = default)
        {
            FileMetaEntity fileInfo = (await fileSearch.SearchAsync(
                query: new FileQuery(UID: id, Scope: scope), ct)).FirstOrDefault()
                ?? throw new ResourceNotFoundException("不存在文件记录");

            var fileName = fileInfo.FileName + fileInfo.Extension;
            var contentType = GetFileMimeType(fileInfo.StorageKey);
            var expiresAt = DateTimeOffset.UtcNow.Add(scope == FileScope.Video ? TimeSpan.FromHours(1) : TimeSpan.FromMinutes(5));
            var url = await directFileStorage.CreateReadUrlAsync(
                fileInfo.StorageKey,
                expiresAt,
                contentType,
                fileName,
                download,
                ct);

            return new FileAccessUrlDto(url, expiresAt, contentType, fileName);
        }

        public async Task<string> GetContentAsync(string fileName, CancellationToken ct)
        {
            await using var stream = await fileStorage.OpenReadAsync(fileName, ct);

            using var reader = new StreamReader(stream);

            return await reader.ReadToEndAsync(ct);
        }
    }
}

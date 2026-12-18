using AqLife.Application.Abstractions.Contracts.File;
using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Application.Abstractions.Search;
using AqLife.Shared.Options;
using AqLife.Web.Middlewares;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using AqLife.Application.File;
using AqLife.Application.File.Service;
using AqLife.Application.File.Upload;
using AqLife.Application.Abstractions.Persistence;
using AqLife.Domain.Entities;
using AqLife.Shared.Tools;
using AqLife.Infrastructure.Persistence;
using AqLife.Domain.Entities.File;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using System.Text.Json;
using AqLife.Application.File.DailyPic;

namespace AqLife.Web.Controllers
{
    [ApiController, Route("[Controller]"), Authorize]
    public class FileController(IMediator mediator, IDataProtectionProvider dataProtectionProvider, FileReader fileReader, IDirectFileStorage directFileStorage, IOptions<FilePolicyOption> filePolicy, IEntityExistenceChecker<CategoryEntity> categoryExistence, FileExtensionContentTypeProvider contentTypeProvider, IDirectMultipartVideoUploadService directVideoUploads, AppStorage storage) : ControllerBase
    {
        [HttpGet("overview")]
        public async Task<FileOverviewDto> GetOverview([FromQuery] FileOverviewQuery query, CancellationToken ct)
            => await mediator.Send(query, ct);

        [HttpGet("DailyPic"),AllowAnonymous]
        public async Task<BingWallpaperResult> GetDailyPic(CancellationToken ct)
            => await mediator.Send(new DailyPicQuery(), ct);

        [HttpGet, AllowAnonymous]
        public async Task<PageResult<FileDto>> SearchFile([FromQuery] FileQuery query, CancellationToken ct)
            => await mediator.Send(query, ct);

        /// <summary>
        /// Verifies the current caller's file visibility and returns a short-lived URL.
        /// File bytes are then transferred directly between the browser and object storage.
        /// </summary>
        [HttpGet("access"), AllowAnonymous]
        public async Task<FileAccessUrlDto> GetFileAccessUrl(
            [FromQuery] Guid uid,
            [FromQuery] FileScope scope = FileScope.Default,
            [FromQuery] bool download = false,
            CancellationToken ct = default)
        {
            if (uid == Guid.Empty) throw new ArgumentException("无效的文件 UID。", nameof(uid));
            var result = await fileReader.CreateAccessUrlAsync(uid, scope, download, ct);
            if (scope == FileScope.Blog)
                await RecordBlogAccessAsync(uid, BlogAccessEventType.Requested, ct);
            return result;
        }

        /// <summary>
        /// 已弃用：文件内容应通过 GET /api/File/access 获取短时授权 URL，并由浏览器直接读取对象存储。
        /// </summary>
        [Obsolete("已弃用：请改用 GET /api/File/access 获取短时授权 URL，并由浏览器直接读取对象存储。")]
        [HttpGet("preview"), AllowAnonymous]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> PreviewFile([FromQuery] PreviewFileQuery query, CancellationToken ct)
        {
            var result = await mediator.Send(query, ct);
            return File(result.FileStream, result.ContentType, enableRangeProcessing: true);
        }

        /// <summary>
        /// 已弃用：请改用 GET /api/File/access 获取视频的短时授权 URL，由浏览器直接读取对象存储。
        /// </summary>
        [Obsolete("已弃用：请改用 GET /api/File/access 获取视频的短时授权 URL，由浏览器直接读取对象存储。")]
        [HttpPost("video-preview-ticket")]
        public async Task<IActionResult> CreateVideoPreviewTicket([FromQuery] Guid uid, CancellationToken ct)
        {
            if (uid == Guid.Empty) return BadRequest("无效的视频 UID");

            // Only issue tickets for an existing video; authenticated FileSearch permits drafts here.
            await fileReader.EnsureReadableAsync(uid, FileScope.Video, ct);

            var protector = dataProtectionProvider
                .CreateProtector("AqLife.VideoPreview.v1")
                .ToTimeLimitedDataProtector();
            var ticket = protector.Protect(uid.ToString("D"), TimeSpan.FromHours(1));
            return Ok(new { ticket });
        }

        /// <summary>
        /// 已弃用：请改用 GET /api/File/access 获取视频的短时授权 URL，由浏览器直接读取对象存储。
        /// </summary>
        [Obsolete("已弃用：请改用 GET /api/File/access 获取视频的短时授权 URL，由浏览器直接读取对象存储。")]
        [HttpGet("video-stream"), AllowAnonymous]
        public async Task<IActionResult> StreamVideoPreview([FromQuery] Guid uid,[FromQuery] string? ticket,CancellationToken ct)
        {
            if (uid == Guid.Empty)
                return Unauthorized();

            if (!string.IsNullOrWhiteSpace(ticket))
            {
                try
                {
                    var protector = dataProtectionProvider
                        .CreateProtector("AqLife.VideoPreview.v1")
                        .ToTimeLimitedDataProtector();
                    var protectedUid = protector.Unprotect(ticket);
                    if (!Guid.TryParse(protectedUid, out var ticketUid) || ticketUid != uid)
                        return Unauthorized();
                }
                catch (CryptographicException)
                {
                    return Unauthorized();
                }
            }
            else
            {
                // Public Markdown pages may embed published videos without an authenticated preview ticket.
                // FileSearch applies the published-only visibility rule to this anonymous lookup.
                await fileReader.EnsureReadableAsync(uid, FileScope.Video, ct);
            }

            // FileSearch exposes unpublished files only to authenticated requests.
            // A validated, file-bound, short-lived ticket is the authorization proof for this media request.
            var originalUser = HttpContext.User;
            if (!string.IsNullOrWhiteSpace(ticket))
            {
                HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "video-preview-ticket")],
                    "VideoPreviewTicket"));
            }
            try
            {
                // R2's SDK response stream is not seekable, so MVC's FileResult cannot
                // implement Range requests for it. Ask storage for only the requested bytes.
                var rangeHeader = Request.Headers["Range"].ToString();
                if (string.IsNullOrWhiteSpace(rangeHeader))
                {
                    var result = await fileReader.ReadAsync(uid, FileScope.Video, ct);
                    return File(result.FileStream, result.ContentType);
                }

                if (!rangeHeader.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase)
                    || rangeHeader.Contains(','))
                    return StatusCode(StatusCodes.Status416RangeNotSatisfiable);

                var rangeParts = rangeHeader[6..].Split('-', 2);
                if (rangeParts.Length != 2
                    || !long.TryParse(rangeParts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var start)
                    || start < 0)
                    return StatusCode(StatusCodes.Status416RangeNotSatisfiable);

                long end = long.MaxValue;
                if (!string.IsNullOrWhiteSpace(rangeParts[1])
                    && (!long.TryParse(rangeParts[1], NumberStyles.None, CultureInfo.InvariantCulture, out end) || end < start))
                    return StatusCode(StatusCodes.Status416RangeNotSatisfiable);

                (string ContentType, AqLife.Application.Abstractions.Contracts.File.Storage.FileStorageRangeReadResult Range) ranged;
                try
                {
                    ranged = await fileReader.ReadRangeAsync(uid, FileScope.Video, start, end, ct);
                }
                catch (ArgumentOutOfRangeException)
                {
                    return StatusCode(StatusCodes.Status416RangeNotSatisfiable);
                }

                await using var stream = ranged.Range.Stream;
                var length = ranged.Range.ContentLength;

                Response.StatusCode = StatusCodes.Status206PartialContent;
                Response.ContentType = ranged.ContentType;
                Response.Headers["Accept-Ranges"] = "bytes";
                Response.Headers["Content-Range"] = $"bytes {ranged.Range.Start}-{ranged.Range.End}/{ranged.Range.TotalLength}";
                Response.ContentLength = length;

                var buffer = new byte[64 * 1024];
                var remaining = length;
                while (remaining > 0)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, remaining)), ct);
                    if (read == 0) break;
                    await Response.Body.WriteAsync(buffer.AsMemory(0, read), ct);
                    remaining -= read;
                }

                return new EmptyResult();
            }
            finally
            {
                HttpContext.User = originalUser;
            }
        }

        /// <summary>
        /// 已弃用：请改用 GET /api/File/access?download=true 获取下载用短时授权 URL，并由浏览器直接读取对象存储。
        /// </summary>
        [Obsolete("已弃用：请改用 GET /api/File/access?download=true 获取下载用短时授权 URL，并由浏览器直接读取对象存储。")]
        [HttpGet("download")]
        [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
        public async Task<IActionResult> DownloadFile([FromQuery] DownloadFileQuery query, CancellationToken ct)
        {
            var result = await mediator.Send(query, ct);
            return File(result.FileStream, result.ContentType, result.FileName, enableRangeProcessing: true);
        }

        /// <summary>
        /// Creates a short-lived, user-bound authorization for a browser-direct R2 PUT.
        /// Video uploads use the separate authenticated R2 Multipart session endpoints.
        /// </summary>
        [HttpPost("direct-upload"), ServiceFilter(typeof(FileUploadFilter))]
        public async Task<IActionResult> CreateDirectUploadIntent(
            [FromBody] DirectUploadIntentRequest request,
            CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            var fileName = Path.GetFileName(request.FileName?.Trim());
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255 || request.FileSize <= 0)
                throw new ArgumentException("文件名或文件大小无效。");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            var policy = filePolicy.Value;
            if (!policy.AllowedUpload.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("不允许上传此文件类型。");
            if (policy.AllowedVideoExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("视频文件请暂时使用断点上传接口。");
            if (request.FileSize > policy.DefaultFileSize)
                throw new ArgumentException("文件大小超出上传限制。");
            if (request.IsTemplate && !policy.AllowedBlogExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException("仅允许将 Markdown 类型文件标记为模板。");

            var baseName = Path.GetFileNameWithoutExtension(fileName);
            if (string.IsNullOrWhiteSpace(baseName) || baseName.Trim().Length > 64)
                throw new ArgumentException("文件名主体不能超过 64 个字符。");
            if (!contentTypeProvider.TryGetContentType(fileName, out var contentType))
                throw new ArgumentException("无法识别文件 MIME 类型。");

            var categoryId = request.CategoryId ?? CategoryEntity.DefaultCategoryId;
            if (categoryId == Guid.Empty || !await categoryExistence.ExistsAsync(categoryId, ct))
                throw new ArgumentException("请选择一个有效的文件分类。");

            var uid = Guid.NewGuid();
            var storageKey = uid + extension;
            var expiresAt = DateTimeOffset.UtcNow.AddMinutes(15);
            var payload = new DirectUploadPayload(
                accountId, uid, storageKey, fileName, request.FileSize, categoryId,
                request.IsTemplate, request.ScheduledTime, contentType);
            var protector = dataProtectionProvider
                .CreateProtector("AqLife.File.DirectUpload.v1")
                .ToTimeLimitedDataProtector();
            var token = protector.Protect(JsonSerializer.Serialize(payload), TimeSpan.FromMinutes(15));
            string uploadUrl;
            try
            {
                uploadUrl = await directFileStorage.CreateUploadUrlAsync(storageKey, contentType, expiresAt, ct);
            }
            catch (NotSupportedException)
            {
                return StatusCode(StatusCodes.Status501NotImplemented, new { message = "当前存储配置不支持浏览器直传。" });
            }

            return Ok(new DirectUploadIntentDto(uid, uploadUrl, token, expiresAt, contentType, storageKey));
        }

        /// <summary>Verifies the completed R2 object and persists its metadata.</summary>
        [HttpPost("direct-upload/complete")]
        public async Task<Guid> CompleteDirectUpload(
            [FromBody] CompleteDirectUploadRequest request,
            CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            return await mediator.Send(new CompleteDirectUploadCommand(request.UploadToken, accountId), ct);
        }

        [HttpPost("upload"), ServiceFilter(typeof(FileUploadFilter)), RequestFormLimits(ValueLengthLimit = 100 << 10)]
        public async Task<Guid> UploadFile([FromForm] CreateFileCommand command, CancellationToken ct=default)
            => await mediator.Send(command, ct);

        [HttpPost("upload/multiple"), ServiceFilter(typeof(FileUploadFilter)), RequestFormLimits(ValueLengthLimit = 100 << 10)]
        public async Task<IEnumerable<Guid>> UploadFiles([FromForm] UploadFilesCommand command, CancellationToken ct = default)
            => await mediator.Send(command, ct);

        [HttpPatch, ServiceFilter(typeof(FileUploadFilter)), RequestSizeLimit(100 << 10)]
        public async Task<Guid> UpdateFile([FromForm] UpdateFileCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);

        /// <summary>创建浏览器直传 R2 的视频 Multipart 会话。</summary>
        [HttpPost("resumable-upload/direct"), ServiceFilter(typeof(FileUploadFilter))]
        public async Task<IActionResult> StartDirectVideoUpload(
            [FromBody] StartVideoUploadCommand command, CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            if (command.CategoryId == Guid.Empty || !await categoryExistence.ExistsAsync(command.CategoryId, ct))
                throw new ArgumentException("请选择一个有效的视频分类。");

            try
            {
                var session = await directVideoUploads.StartAsync(
                    new StartVideoUploadRequest(command.FileName, command.FileSize, command.CategoryId, command.ChunkSize),
                    accountId, ct);
                return Ok(session);
            }
            catch (NotSupportedException)
            {
                return StatusCode(
                    StatusCodes.Status501NotImplemented,
                    new { message = "当前存储配置不支持 R2 Multipart 直传。" });
            }
        }

        [HttpGet("resumable-upload/direct/{uploadId:guid}")]
        public async Task<ResumableUploadStatus> GetDirectVideoUploadStatus(Guid uploadId, CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            return await directVideoUploads.GetStatusAsync(uploadId, accountId, ct);
        }

        [HttpGet("resumable-upload/direct/{uploadId:guid}/parts/{index:int}/url")]
        public async Task<IActionResult> GetDirectVideoPartUrl(Guid uploadId, int index, CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            var url = await directVideoUploads.CreatePartUploadUrlAsync(uploadId, index, accountId, ct);
            return Ok(new { url });
        }

        [HttpPost("resumable-upload/direct/{uploadId:guid}/complete"), ServiceFilter(typeof(FileUploadFilter))]
        public async Task<Guid> CompleteDirectVideoUpload(Guid uploadId, CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            var payload = await directVideoUploads.CompleteAsync(uploadId, accountId, ct);
            if (!await categoryExistence.ExistsAsync(payload.CategoryId, ct))
                throw new ArgumentException("上传期间所选视频分类已不存在，请重新选择分类并上传。");

            var protector = dataProtectionProvider
                .CreateProtector("AqLife.File.DirectUpload.v1")
                .ToTimeLimitedDataProtector();
            var token = protector.Protect(JsonSerializer.Serialize(payload), TimeSpan.FromMinutes(15));
            var uid = await mediator.Send(new CompleteDirectUploadCommand(token, accountId), ct);
            await directVideoUploads.DeleteSessionAsync(uploadId);
            return uid;
        }

        [HttpDelete("resumable-upload/direct/{uploadId:guid}")]
        public async Task<IActionResult> AbortDirectVideoUpload(Guid uploadId, CancellationToken ct)
        {
            var accountId = User.TryGetAccountId()
                ?? throw new UnauthorizedAccessException("当前用户身份无效。");
            await directVideoUploads.AbortAsync(uploadId, accountId, ct);
            return NoContent();
        }

        /// <summary>创建视频断点上传任务。</summary>
        [HttpPost("resumable-upload"), ServiceFilter(typeof(FileUploadFilter))]
        public async Task<ResumableUploadSession> StartVideoUpload([FromBody] StartVideoUploadCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);

        /// <summary>上传单个视频分片。分片大小上限为 8 MiB，允许通过任务状态查询已成功的分片。</summary>
        [HttpPut("resumable-upload/{uploadId:guid}/chunks/{index:int}"), RequestSizeLimit(9 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 9 * 1024 * 1024)]
        public async Task<IActionResult> UploadVideoChunk(Guid uploadId, int index, IFormFile chunk, CancellationToken ct)
        {
            await mediator.Send(new UploadVideoChunkCommand(uploadId, index, chunk), ct);
            return NoContent();
        }

        [HttpGet("resumable-upload/{uploadId:guid}")]
        public async Task<ResumableUploadStatus> GetVideoUploadStatus(Guid uploadId, CancellationToken ct)
            => await mediator.Send(new GetVideoUploadStatusQuery(uploadId), ct);

        /// <summary>校验所有分片并合并，之后交由现有文件管线完成哈希、去重、元数据和存储。</summary>
        [HttpPost("resumable-upload/{uploadId:guid}/complete"), ServiceFilter(typeof(FileUploadFilter))]
        public async Task<Guid> CompleteVideoUpload(Guid uploadId, CancellationToken ct)
            => await mediator.Send(new CompleteVideoUploadCommand(uploadId), ct);

        /// <summary>根据 SHA-256 哈希检查文件是否已经存在。</summary>
        [HttpPost("hash/check")]
        public async Task<FileHashCheckResult> CheckFileHash([FromBody] CheckFileHashQuery query, CancellationToken ct)
            => await mediator.Send(query, ct);

        [HttpPatch("preview/complete"), AllowAnonymous]
        public async Task<Guid> BlogViewed([FromQuery] BlogPreviewCompleteCommand command, CancellationToken ct)
        {
            var uid = await mediator.Send(command, ct);
            await RecordBlogAccessAsync(uid, BlogAccessEventType.ReadCompleted, ct);
            return uid;
        }

        private async Task RecordBlogAccessAsync(Guid fileUid, string eventType, CancellationToken ct)
        {
            var forwardedIp = Request.Headers["CF-Connecting-IP"].FirstOrDefault();
            if (!IPAddress.TryParse(forwardedIp, out var clientIp))
                clientIp = HttpContext.Connection.RemoteIpAddress;

            var accountUid = User.Identity?.IsAuthenticated == true
                ? User.TryGetAccountId()
                : null;
            var userAgent = Request.Headers.UserAgent.ToString();
            storage.BlogAccessRecords.Add(new BlogAccessRecordEntity(
                fileUid,
                eventType,
                clientIp?.ToString() ?? "unknown",
                string.IsNullOrWhiteSpace(userAgent) ? null : userAgent[..Math.Min(userAgent.Length, 512)],
                accountUid));
            await storage.SaveChangesAsync(ct);
        }

        [HttpPatch("tag")]
        public async Task<Guid> UpdateFileTag(UpdateFileTagCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);

        [HttpPatch("category")]
        public async Task<Guid> UpdateFileCategory(UpdateFileCategoryCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);

        [HttpDelete]
        public async Task DeleteFile(DeleteFileCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);

        [HttpPatch("CancelSchedule")]
        public async Task<Guid> CancelSchedule(CancelScheduledFileCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);

        [HttpPatch("schedule")]
        public async Task<Guid> ScheduleFile(ScheduledFileCommand command, CancellationToken ct)
            => await mediator.Send(command, ct);
    }
}

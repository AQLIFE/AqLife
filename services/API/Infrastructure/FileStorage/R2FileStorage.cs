using Amazon.S3;
using Amazon.S3.Model;
using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Shared.Options;
using Microsoft.Extensions.Options;

namespace AqLife.Infrastructure.FileStorage
{
    public class R2FileStorage(IAmazonS3 client, IOptions<R2Options> options) : IFileStorage, IDirectFileStorage
    {
        private readonly string bucketName = options.Value.BucketName;

        public async Task SaveAsync(Stream content, string key, CancellationToken ct = default)
        {
            await client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = bucketName,
                    Key = key,
                    InputStream = content,
                    DisablePayloadSigning = true,
                    DisableDefaultChecksumValidation = true
                },
                ct);
        }

        public async Task<bool> DeleteAsync(string key, CancellationToken ct = default)
        {
            await client.DeleteObjectAsync(new DeleteObjectRequest { BucketName = bucketName, Key = key }, ct);
            return true;
        }

        public async Task<FileStorageRangeReadResult> OpenReadRangeAsync(
            string key, long start, long end, CancellationToken ct = default)
        {
            var metadata = await client.GetObjectMetadataAsync(
                new GetObjectMetadataRequest { BucketName = bucketName, Key = key }, ct);

            var totalLength = metadata.ContentLength;
            if (totalLength <= 0 || start < 0 || end < start || start >= totalLength)
                throw new ArgumentOutOfRangeException(nameof(start), "请求的文件字节范围无效。");

            end = Math.Min(end, totalLength - 1);
            var response = await client.GetObjectAsync(
                new GetObjectRequest { BucketName = bucketName, Key = key, ByteRange = new ByteRange(start, end) }, ct);
            return new FileStorageRangeReadResult(response.ResponseStream, totalLength, start, end);
        }

        public async Task<Stream> OpenReadAsync(string key, CancellationToken ct = default)
        {
            var response = await client.GetObjectAsync(new GetObjectRequest { BucketName = bucketName, Key = key }, ct);
            return response.ResponseStream;
        }

        public async Task<IReadOnlyCollection<FileStorageObject>> ListObjectsAsync(CancellationToken ct = default)
        {
            var objects = new List<FileStorageObject>();
            string? continuationToken = null;

            do
            {
                var response = await client.ListObjectsV2Async(
                    new ListObjectsV2Request
                    {
                        BucketName = bucketName,
                        ContinuationToken = continuationToken,
                        MaxKeys = 1000
                    },
                    ct);

                foreach (var item in response.S3Objects ?? [])
                {
                    var lastModified = item.LastModified
                        ?? throw new InvalidDataException($"R2 对象 {item.Key} 缺少最后修改时间。");
                    var size = item.Size
                        ?? throw new InvalidDataException($"R2 对象 {item.Key} 缺少文件大小。");
                    var modifiedAt = DateTime.SpecifyKind(lastModified, DateTimeKind.Utc);
                    objects.Add(new FileStorageObject(item.Key, size, new DateTimeOffset(modifiedAt)));
                }

                continuationToken = response.IsTruncated == true
                    ? response.NextContinuationToken
                    : null;
            }
            while (!string.IsNullOrWhiteSpace(continuationToken));

            return objects;
        }

        public Task<string> CreateUploadUrlAsync(
            string key, string contentType, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = key,
                Verb = HttpVerb.PUT,
                ContentType = contentType,
                Expires = expiresAt.UtcDateTime
            };
            return Task.FromResult(client.GetPreSignedURL(request));
        }

        public Task<string> CreateReadUrlAsync(
            string key, DateTimeOffset expiresAt, string contentType, string fileName, bool download, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var safeName = Path.GetFileName(fileName);
            var disposition = download
                ? $"attachment; filename*=UTF-8''{Uri.EscapeDataString(safeName)}"
                : $"inline; filename*=UTF-8''{Uri.EscapeDataString(safeName)}";
            var request = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = key,
                Verb = HttpVerb.GET,
                Expires = expiresAt.UtcDateTime,
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentType = contentType,
                    ContentDisposition = disposition
                }
            };
            return Task.FromResult(client.GetPreSignedURL(request));
        }

        public async Task<DirectObjectMetadata> GetMetadataAsync(string key, CancellationToken cancellationToken = default)
        {
            var response = await client.GetObjectMetadataAsync(
                new GetObjectMetadataRequest { BucketName = bucketName, Key = key }, cancellationToken);
            return new DirectObjectMetadata(response.ContentLength, response.ETag, response.Headers.ContentType);
        }

        public async Task<string> CreateMultipartUploadAsync(
            string key, string contentType, CancellationToken cancellationToken = default)
        {
            var response = await client.InitiateMultipartUploadAsync(
                new InitiateMultipartUploadRequest
                {
                    BucketName = bucketName,
                    Key = key,
                    ContentType = contentType
                },
                cancellationToken);
            return response.UploadId;
        }

        public Task<string> CreateMultipartPartUploadUrlAsync(
            string key, string uploadId, int partNumber, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (partNumber is < 1 or > 10000)
                throw new ArgumentOutOfRangeException(nameof(partNumber));

            var request = new GetPreSignedUrlRequest
            {
                BucketName = bucketName,
                Key = key,
                Verb = HttpVerb.PUT,
                UploadId = uploadId,
                PartNumber = partNumber,
                Expires = expiresAt.UtcDateTime
            };
            return Task.FromResult(client.GetPreSignedURL(request));
        }

        public async Task<IReadOnlyCollection<DirectMultipartPartInfo>> ListMultipartPartsAsync(
            string key, string uploadId, CancellationToken cancellationToken = default)
        {
            var parts = new List<DirectMultipartPartInfo>();
            string? marker = null;
            do
            {
                var response = await client.ListPartsAsync(
                    new ListPartsRequest
                    {
                        BucketName = bucketName,
                        Key = key,
                        UploadId = uploadId,
                        PartNumberMarker = marker
                    },
                    cancellationToken);

                parts.AddRange((response.Parts ?? []).Select(part =>
                    new DirectMultipartPartInfo(
                        part.PartNumber ?? throw new InvalidDataException("R2 返回了缺少序号的 Multipart 分片。"),
                        part.ETag,
                        part.Size ?? throw new InvalidDataException("R2 返回了缺少大小的 Multipart 分片。"))));

                if (response.IsTruncated == true && response.NextPartNumberMarker is null)
                    throw new InvalidDataException("R2 Multipart 分页响应缺少下一页标记。");
                marker = response.IsTruncated == true
                    ? response.NextPartNumberMarker?.ToString(System.Globalization.CultureInfo.InvariantCulture)
                    : null;
            }
            while (!string.IsNullOrEmpty(marker));

            return parts;
        }

        public async Task CompleteMultipartUploadAsync(
            string key, string uploadId, IReadOnlyCollection<DirectMultipartPart> parts, CancellationToken cancellationToken = default)
        {
            if (parts.Count == 0)
                throw new ArgumentException("Multipart upload must contain at least one completed part.", nameof(parts));

            var orderedParts = parts.OrderBy(part => part.PartNumber).ToArray();
            if (orderedParts.Select(part => part.PartNumber).Distinct().Count() != orderedParts.Length
                || orderedParts.Any(part => part.PartNumber is < 1 or > 10000 || string.IsNullOrWhiteSpace(part.ETag)))
                throw new ArgumentException("Multipart part list contains invalid or duplicate entries.", nameof(parts));

            await client.CompleteMultipartUploadAsync(
                new CompleteMultipartUploadRequest
                {
                    BucketName = bucketName,
                    Key = key,
                    UploadId = uploadId,
                    PartETags = orderedParts.Select(part => new PartETag(part.PartNumber, part.ETag)).ToList()
                },
                cancellationToken);
        }

        public async Task AbortMultipartUploadAsync(string key, string uploadId, CancellationToken cancellationToken = default)
        {
            await client.AbortMultipartUploadAsync(
                new AbortMultipartUploadRequest { BucketName = bucketName, Key = key, UploadId = uploadId },
                cancellationToken);
        }
    }
}
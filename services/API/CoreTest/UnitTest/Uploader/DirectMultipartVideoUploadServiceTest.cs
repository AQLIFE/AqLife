using AqLife.Application.Abstractions.Contracts.File.Storage;
using AqLife.Application.File;
using AqLife.Application.File.Service;
using AqLife.Application.File.Upload;
using AqLife.Shared.Options;
using Microsoft.Extensions.Options;

namespace AqLife.CoreTest.UnitTest.Uploader;

public sealed class DirectMultipartVideoUploadServiceTest : IDisposable
{
    private const int PartSize = 16 * 1024 * 1024;
    private readonly string _root = Path.Combine(
        Path.GetTempPath(), "AqLife-DirectMultipartUploadTests", Guid.NewGuid().ToString("N"));
    private readonly FakeDirectFileStorage _storage = new();
    private readonly DirectMultipartVideoUploadService _service;
    private readonly Guid _accountId = Guid.NewGuid();
    private readonly Guid _categoryId = Guid.NewGuid();

    public DirectMultipartVideoUploadServiceTest()
    {
        Directory.CreateDirectory(_root);
        _service = new DirectMultipartVideoUploadService(
            _storage,
            Options.Create(new FilePolicyOption
            {
                StoragePath = _root,
                StorageUnit = 0,
                VideoMaxFileSize = 128 * 1024 * 1024,
                AllowedVideoExtensions = [".mp4", ".webm"]
            }));
    }

    [Fact]
    public async Task StartAsync_ShouldUseAtLeastR2MinimumPartSize_AndBindSessionToAccount()
    {
        var session = await _service.StartAsync(
            new StartVideoUploadRequest("movie.mp4", PartSize + 1, _categoryId, 4 * 1024 * 1024),
            _accountId, CancellationToken.None);

        Assert.Equal(PartSize, session.ChunkSize);
        Assert.Equal(2, session.ChunkCount);
        Assert.Equal("video/mp4", _storage.LastContentType);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _service.GetStatusAsync(session.UploadId, Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetStatusAsync_ShouldTreatNullPartCollectionAsAnEmptyUpload()
    {
        var session = await _service.StartAsync(
            new StartVideoUploadRequest("movie.mp4", PartSize + 1, _categoryId, PartSize),
            _accountId, CancellationToken.None);
        _storage.ReturnNullParts = true;

        var status = await _service.GetStatusAsync(session.UploadId, _accountId, CancellationToken.None);

        Assert.Empty(status.UploadedChunks);
    }

    [Fact]
    public async Task CompleteAsync_ShouldValidateServerObservedParts_AndKeepCompletedSessionResumable()
    {
        var session = await _service.StartAsync(
            new StartVideoUploadRequest("movie.mp4", PartSize + 1, _categoryId, PartSize),
            _accountId, CancellationToken.None);

        _storage.Parts =
        [
            new DirectMultipartPartInfo(1, "\"etag-1\"", PartSize),
            new DirectMultipartPartInfo(2, "\"etag-2\"", 1)
        ];

        var payload = await _service.CompleteAsync(session.UploadId, _accountId, CancellationToken.None);
        Assert.NotEqual(Guid.Empty, session.UploadId);
        Assert.Equal(_accountId, payload.AccountId);
        Assert.Equal(session.FileSize, payload.FileSize);
        Assert.Equal(2, _storage.CompletedParts.Count);

        var status = await _service.GetStatusAsync(session.UploadId, _accountId, CancellationToken.None);
        Assert.Equal(new[] { 0, 1 }, status.UploadedChunks);
        Assert.Equal(1, _storage.ListPartsCalls);
    }

    [Fact]
    public async Task CompleteAsync_ShouldRejectMissingOrIncorrectParts()
    {
        var session = await _service.StartAsync(
            new StartVideoUploadRequest("movie.webm", PartSize + 1, _categoryId, PartSize),
            _accountId, CancellationToken.None);

        _storage.Parts = [new DirectMultipartPartInfo(1, "\"etag-1\"", PartSize)];

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.CompleteAsync(session.UploadId, _accountId, CancellationToken.None));

        Assert.False(_storage.WasCompleted);
    }

    [Fact]
    public async Task CreatePartUploadUrl_ShouldRejectOutOfRangeIndexes()
    {
        var session = await _service.StartAsync(
            new StartVideoUploadRequest("movie.mp4", 100, _categoryId, PartSize),
            _accountId, CancellationToken.None);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.CreatePartUploadUrlAsync(session.UploadId, -1, _accountId, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.CreatePartUploadUrlAsync(session.UploadId, session.ChunkCount, _accountId, CancellationToken.None));
    }

    private sealed class FakeDirectFileStorage : IDirectFileStorage
    {
        public string LastContentType { get; private set; } = string.Empty;
        public IReadOnlyCollection<DirectMultipartPartInfo> Parts { get; set; } = [];
        public IReadOnlyCollection<DirectMultipartPart> CompletedParts { get; private set; } = [];
        public int ListPartsCalls { get; private set; }
        public bool WasCompleted { get; private set; }
        public bool ReturnNullParts { get; set; }

        public Task<string> CreateUploadUrlAsync(string key, string contentType, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
            => Task.FromResult("https://example.invalid/upload");

        public Task<string> CreateReadUrlAsync(string key, DateTimeOffset expiresAt, string contentType, string fileName, bool download, CancellationToken cancellationToken = default)
            => Task.FromResult("https://example.invalid/read");

        public Task<DirectObjectMetadata> GetMetadataAsync(string key, CancellationToken cancellationToken = default)
            => Task.FromResult(new DirectObjectMetadata(0, null, null));

        public Task<string> CreateMultipartUploadAsync(string key, string contentType, CancellationToken cancellationToken = default)
        {
            LastContentType = contentType;
            return Task.FromResult("multipart-upload-id");
        }

        public Task<string> CreateMultipartPartUploadUrlAsync(string key, string uploadId, int partNumber, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
            => Task.FromResult($"https://example.invalid/part/{partNumber}");

        public Task<IReadOnlyCollection<DirectMultipartPartInfo>> ListMultipartPartsAsync(string key, string uploadId, CancellationToken cancellationToken = default)
        {
            ListPartsCalls++;
            return Task.FromResult(ReturnNullParts ? null! : Parts);
        }

        public Task CompleteMultipartUploadAsync(string key, string uploadId, IReadOnlyCollection<DirectMultipartPart> parts, CancellationToken cancellationToken = default)
        {
            WasCompleted = true;
            CompletedParts = parts;
            return Task.CompletedTask;
        }

        public Task AbortMultipartUploadAsync(string key, string uploadId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}

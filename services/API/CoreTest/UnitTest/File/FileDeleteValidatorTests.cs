using AqLife.Application.Abstractions.Contracts.File;
using AqLife.Application.File;
using AqLife.Application.File.Service;
using AqLife.Application.File.Validator;
using AqLife.Shared.Exceptions;

namespace AqLife.CoreTest.UnitTest.File;

public sealed class FileDeleteValidatorTests
{
    [Fact]
    public async Task VerifyAsync_AllowsFileWhenNoModuleReferencesIt()
    {
        var checker = new FileReferenceChecker([new StubFileReferenceProvider(false)]);
        var validator = new FileDeleteValidtor(checker);

        await validator.VerifyAsync(new DeleteFileCommand(Guid.NewGuid()));
    }

    [Fact]
    public async Task VerifyAsync_RejectsFileWhenAnyModuleReferencesIt()
    {
        var checker = new FileReferenceChecker([new StubFileReferenceProvider(true)]);
        var validator = new FileDeleteValidtor(checker);

        await Assert.ThrowsAsync<RequestCheckException>(
            () => validator.VerifyAsync(new DeleteFileCommand(Guid.NewGuid())));
    }

    private sealed class StubFileReferenceProvider(bool isReferenced) : IFileReferenceProvider
    {
        public Task<bool> IsReferencedAsync(Guid fileId, CancellationToken cancellationToken = default)
            => Task.FromResult(isReferenced);
    }
}

using AqLife.Application.File.Service;
using Core.Validators;

namespace AqLife.Application.File.Validator;

/// <summary>不允许删除仍被其他业务模块引用的文件。</summary>
public sealed class FileDeleteValidtor(FileReferenceChecker referenceChecker)
    : AbstractValidator<DeleteFileCommand>
{
    protected override string ErrorMessage { init; get; } =
        "预期删除的文件被其他业务依赖着,不允许删除";

    protected override async Task<bool> IsValidAsync(DeleteFileCommand command, CancellationToken ct)
        => !await referenceChecker.IsReferencedAsync(command.UID, ct);
}

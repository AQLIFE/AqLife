using AqLife.Application.Abstractions.Persistence;
using AqLife.Application.Abstractions.Search;
using AqLife.Application.File;
using AqLife.Domain.Entities;
using AqLife.Domain.Entities.File;
using AqLife.Shared.Options;
using Core.Validators;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AqLife.Application.File.Features.UpdateFile;

public class FileUpdateValidtor(IOptions<FilePolicyOption> options) : AbstractValidator<UpdateFileCommand>
{
    protected override string ErrorMessage { init; get; } = "不允许更新非 MD 文件";
    protected override Task<bool> IsValidAsync(UpdateFileCommand command, CancellationToken ct)
    {
        foreach (var file in command.GetFiles())
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!options.Value.AllowedDownload.Contains(ext)) return Task.FromResult(false);
        }
        return Task.FromResult(true);
    }
}

public class FileNameConsistencyValidtor(ISearch<FileQuery, PageResult<FileDto>, FileMetaEntity> search)
    : AbstractValidator<UpdateFileCommand>
{
    protected override string ErrorMessage { init; get; } = "更新文件名必须与原文件一致";
    protected override async Task<bool> IsValidAsync(UpdateFileCommand command, CancellationToken ct)
    {
        var fileCache = await search.SearchAsync(new FileQuery(UID: command.UID, Scope: FileScope.All), ct);
        return command.File.FileName == (fileCache.First().FileName + fileCache.First().Extension);
    }
}

public class UpdateFileCategoryValidator(IEntityExistenceChecker<CategoryEntity> categories) : AbstractValidator<UpdateFileCategoryCommand>
{
    protected override string ErrorMessage { init; get; } = "预期分类不存在";
    protected override Task<bool> IsValidAsync(UpdateFileCategoryCommand command, CancellationToken ct)
        => command.categoryId is null
            ? Task.FromResult(true)
            : categories.ExistsAsync(command.categoryId.Value, ct);
}

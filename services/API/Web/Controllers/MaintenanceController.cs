using AqLife.Application.File;
using AqLife.Application.File.Service;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AqLife.Web.Controllers;

/// <summary>只读运维检查接口。深入博文媒体扫描通过 POST 手动触发，不会在普通请求中自动执行。</summary>
[ApiController, Route("[controller]"), Authorize]
public sealed class MaintenanceController(FileMaintenanceService maintenanceService, IMediator mediator) : ControllerBase
{
    /// <summary>列出 R2/本地存储中没有对应 FileMeta 数据库记录的对象，不执行删除。</summary>
    [HttpGet("storage/orphans")]
    public Task<StorageOrphanReportDto> GetStorageOrphans(CancellationToken cancellationToken)
        => maintenanceService.FindOrphanedObjectsAsync(cancellationToken);

    /// <summary>批量删除仍未登记到数据库的存储对象。</summary>
    [HttpPost("storage/orphans/delete")]
    public Task<DeleteOrphanObjectsResult> DeleteOrphanObjects(
        [FromBody] DeleteOrphanObjectsRequest request,
        CancellationToken cancellationToken)
    {
        var keys = request.Keys?
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Distinct(StringComparer.Ordinal)
            .ToArray() ?? [];

        if (keys.Length == 0)
            throw new ArgumentException("请至少选择一个对象。");
        if (keys.Length > 100)
            throw new ArgumentException("单次最多删除 100 个对象，请分批操作。");

        return maintenanceService.DeleteOrphanedObjectsAsync(keys, cancellationToken);
    }

    /// <summary>列出未被博文或收藏媒体引用的已登记文件；博文扫描不完整时不会返回可清理候选。</summary>
    [HttpGet("storage/unreferenced-files")]
    public Task<UnreferencedFileReportDto> GetUnreferencedFiles(CancellationToken cancellationToken)
        => maintenanceService.FindUnreferencedFilesAsync(cancellationToken);

    /// <summary>批量删除候选文件。每个文件仍会经过现有跨模块引用校验。</summary>
    [HttpPost("storage/unreferenced-files/delete")]
    public async Task<DeleteUnreferencedFilesResult> DeleteUnreferencedFiles(
        [FromBody] DeleteUnreferencedFilesRequest request,
        CancellationToken cancellationToken)
    {
        var fileUids = request.FileUids?
            .Where(uid => uid != Guid.Empty)
            .Distinct()
            .ToArray() ?? [];

        if (fileUids.Length == 0)
            throw new ArgumentException("请至少选择一个文件。");
        if (fileUids.Length > 100)
            throw new ArgumentException("单次最多删除 100 个文件，请分批操作。");

        var results = new List<DeleteUnreferencedFileItemResult>(fileUids.Length);
        foreach (var fileUid in fileUids)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await mediator.Send(new DeleteFileCommand(fileUid), cancellationToken);
                results.Add(new DeleteUnreferencedFileItemResult(fileUid, true, null));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                results.Add(new DeleteUnreferencedFileItemResult(fileUid, false, exception.Message));
            }
        }

        return new DeleteUnreferencedFilesResult(
            fileUids.Length, results.Count(result => result.Deleted), results);
    }

    /// <summary>手动扫描所有博文的 Markdown/HTML，汇总其中引用的图片和视频。</summary>
    [HttpPost("blogs/media-scan")]
    public Task<BlogMediaScanReportDto> ScanBlogMedia(CancellationToken cancellationToken)
        => maintenanceService.ScanBlogMediaAsync(cancellationToken);
}

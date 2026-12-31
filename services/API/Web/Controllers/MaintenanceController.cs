using AqLife.Application.File.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AqLife.Web.Controllers;

/// <summary>只读运维检查接口。深入博文媒体扫描通过 POST 手动触发，不会在普通请求中自动执行。</summary>
[ApiController, Route("[controller]"), Authorize]
public sealed class MaintenanceController(FileMaintenanceService maintenanceService) : ControllerBase
{
    /// <summary>列出 R2/本地存储中没有对应 FileMeta 数据库记录的对象，不执行删除。</summary>
    [HttpGet("storage/orphans")]
    public Task<StorageOrphanReportDto> GetStorageOrphans(CancellationToken cancellationToken)
        => maintenanceService.FindOrphanedObjectsAsync(cancellationToken);

    /// <summary>手动扫描所有博文的 Markdown/HTML，汇总其中引用的图片和视频。</summary>
    [HttpPost("blogs/media-scan")]
    public Task<BlogMediaScanReportDto> ScanBlogMedia(CancellationToken cancellationToken)
        => maintenanceService.ScanBlogMediaAsync(cancellationToken);
}

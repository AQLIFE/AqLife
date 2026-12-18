namespace AqLife.Application.File.DailyPic;
public class BingWallpaperResult
{
    public string ImageUrl { get; set; } = string.Empty;      // 图片完整地址
    public string SourceUrl { get; set; } = string.Empty;     // 来源/版权链接 (copyrightlink)
    public string Copyright { get; set; } = string.Empty;     // 版权文字（可选）
    public string Title { get; set; } = string.Empty;         // 标题（可选）
}
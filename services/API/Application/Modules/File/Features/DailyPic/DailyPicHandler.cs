using AqLife.Application.File.DailyPic;
using AqLife.Application.File.Service;
using AqLife.Shared.Exceptions;
using AqLife.Shared.Options;
using MediatR;
using System.Net.Http;
using System.Text.Json;

namespace AqLife.Application.File.Handler
{
    public class DailyPicQueryHandler: IRequestHandler<DailyPicQuery, BingWallpaperResult>
    {
        public async Task<BingWallpaperResult> Handle(DailyPicQuery query, CancellationToken ct)
        => await BingWallpaperService.GetDailyWallpaperAsync(ct:ct);
    }

    public static class BingWallpaperService
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        /// <summary>
        /// 获取 Bing 每日壁纸
        /// </summary>
        /// <param name="mkt">地区，默认 zh-CN</param>
        /// <param name="idx">偏移天数，0=今天，1=昨天</param>
        /// <param name="uhd">是否返回 4K 分辨率</param>
        public static async Task<BingWallpaperResult> GetDailyWallpaperAsync( string mkt = "zh-CN", int idx = 0, bool uhd = true,CancellationToken ct = default)
        {
            // 官方原始接口
            var apiUrl = $"https://www.bing.com/HPImageArchive.aspx?format=js&idx={idx}&n=1&mkt={mkt}";

            try
            {
                var response = await _httpClient.GetStringAsync(apiUrl,ct);
                using var doc = JsonDocument.Parse(response);

                var image = doc.RootElement.GetProperty("images")[0];

                var urlBase = image.GetProperty("urlbase").GetString();
                var copyrightLink = image.GetProperty("copyrightlink").GetString() ?? string.Empty;
                var copyright = image.TryGetProperty("copyright", out var c) ? c.GetString() ?? "" : "";
                var title = image.TryGetProperty("title", out var t) ? t.GetString() ?? "" : "";

                // 拼接完整图片地址
                // UHD 是 4K，否则默认 1920x1080
                string imageUrl = uhd
                    ? $"https://www.bing.com{urlBase}_UHD.jpg"
                    : $"https://www.bing.com{urlBase}_1920x1080.jpg";

                return new BingWallpaperResult
                {
                    ImageUrl = imageUrl,
                    SourceUrl = copyrightLink,
                    Copyright = copyright,
                    Title = title
                };
            }
            catch (Exception ex)
            {
                // 根据需要记录日志
                throw new ResourceNotFoundException($"获取 Bing 壁纸失败: {ex.Message}");
            }
        }
    }
}
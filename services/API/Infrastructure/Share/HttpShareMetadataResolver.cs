using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;
using AqLife.Application.Share;
using AqLife.Domain.Entities.Share;

namespace AqLife.Infrastructure.Share;

/// <summary>
/// Resolves public metadata for explicitly supported share platforms.
/// Unknown hosts are classified but never fetched.
/// </summary>
public sealed class HttpShareMetadataResolver(IHttpClientFactory httpClientFactory) : IShareMetadataResolver
{
    private const int MaxHtmlBytes = 1024 * 1024;
    private const string ClientName = "ShareMetadata";

    public async Task<ShareMetadataPreview> ResolveAsync(string url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Length > 2048
            || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !uri.IsDefaultPort
            || string.IsNullOrWhiteSpace(uri.Host)
            || !string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new ArgumentException("请输入有效的 HTTPS 分享链接（仅支持标准 443 端口）。", nameof(url));
        }

        // Keep fragments in the saved source URL (for example, Netease Music hash routes).
        // HttpClient does not send URI fragments in the HTTP request.
        var (contentType, platform, supported) = IdentifyPlatform(uri.Host);

        if (!supported)
        {
            return new ShareMetadataPreview(
                uri.ToString(), contentType, platform, null, null, null, null, null,
                false, false,
                "已识别为通用博客链接。当前仅自动解析已适配平台，其他博客请手动补充元数据。");
        }

        try
        {
            var client = httpClientFactory.CreateClient(ClientName);

            // QQ Music pages often expose little or no Open Graph metadata.
            // Resolve the public song detail endpoint first using the source song ID.
            if (platform == SharePlatform.QQMusic)
            {
                var qqSong = await TryResolveQqMusicSongAsync(client, uri, cancellationToken);
                if (qqSong is not null && qqSong.HasAnyMetadata)
                {
                    return new ShareMetadataPreview(
                        uri.ToString(),
                        contentType,
                        platform,
                        qqSong.Title,
                        qqSong.Creator,
                        qqSong.Album is null ? null : $"专辑：{qqSong.Album}",
                        null,
                        qqSong.CoverUrl,
                        true,
                        true,
                        null);
                }
            }

            if (platform == SharePlatform.Bilibili)
            {
                // Direct BV/av links can be resolved without requesting the HTML page,
                // which may contain a login interstitial. Only b23.tv short links need
                // one safe redirect-resolution request first.
                var videoMetadata = await TryResolveBilibiliVideoAsync(client, uri, uri, cancellationToken);
                if (videoMetadata is not null)
                    return videoMetadata;

                if (uri.Host.Equals("b23.tv", StringComparison.OrdinalIgnoreCase))
                {
                    var (shortResponse, shortFinalUri) = await SendWithSafeRedirectsAsync(
                        client, uri, cancellationToken);
                    using (shortResponse)
                    {
                        if (!IsRedirect(shortResponse.StatusCode))
                        {
                            videoMetadata = await TryResolveBilibiliVideoAsync(
                                client, uri, shortFinalUri, cancellationToken);
                            if (videoMetadata is not null)
                                return videoMetadata;
                        }
                    }
                }

                return EmptyPreview(uri, contentType, platform,
                    "已识别 Bilibili 视频，但公开视频信息接口暂时未返回数据，请稍后重试或手动补充。");
            }

            var (response, finalUri) = await SendWithSafeRedirectsAsync(client, uri, cancellationToken);
            using (response)
            {
                var pageUri = finalUri;

                // Each redirect is followed only after scheme, port and platform-host validation.
                if (IsRedirect(response.StatusCode))
                {
                    return EmptyPreview(uri, contentType, platform,
                        "来源平台返回了无法安全跟随的跳转，已停止解析。");
                }

                if (!response.IsSuccessStatusCode)
                {
                    return EmptyPreview(uri, contentType, platform,
                        $"来源平台暂时无法读取内容（HTTP {(int)response.StatusCode}）。");
                }

                var mediaType = response.Content.Headers.ContentType?.MediaType;
                if (!string.Equals(mediaType, "text/html", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(mediaType, "application/xhtml+xml", StringComparison.OrdinalIgnoreCase))
                {
                    return EmptyPreview(uri, contentType, platform, "来源地址没有返回可解析的 HTML 页面。");
                }

                if (response.Content.Headers.ContentLength is > MaxHtmlBytes)
                    return EmptyPreview(uri, contentType, platform, "来源页面过大，已停止解析。");

                var html = await ReadLimitedAsync(response, cancellationToken);
                var metadata = HtmlMetadata.Parse(html, pageUri, platform == SharePlatform.Cnblogs);

                var resolved = metadata.HasAnyMetadata;
                return new ShareMetadataPreview(
                    uri.ToString(),
                    contentType,
                    platform,
                    metadata.Title,
                    metadata.Creator,
                    metadata.Description,
                    metadata.PublishedAt,
                    metadata.CoverUrl,
                    true,
                    resolved,
                    resolved ? null : "已识别平台，但页面未提供可读取的公开元数据，请手动补充。");
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return EmptyPreview(uri, contentType, platform, "读取来源页面超时，请稍后重试。");
        }
        catch (HttpRequestException)
        {
            return EmptyPreview(uri, contentType, platform, "暂时无法安全连接来源平台，请检查链接或稍后重试。");
        }
        catch (System.Net.Sockets.SocketException)
        {
            return EmptyPreview(uri, contentType, platform, "来源平台域名解析或网络连接失败，请稍后重试。");
        }
        catch (InvalidDataException ex)
        {
            return EmptyPreview(uri, contentType, platform, ex.Message);
        }
    }

    private sealed record QqSongMetadata(
        string? Title, string? Creator, string? Album, string? CoverUrl)
    {
        public bool HasAnyMetadata =>
            Title is not null || Creator is not null || Album is not null || CoverUrl is not null;
    }

    private async Task<QqSongMetadata?> TryResolveQqMusicSongAsync(
        HttpClient client, Uri sourceUri, CancellationToken cancellationToken)
    {
        if (!TryGetQqSongIdentifier(sourceUri, out var identifier, out var isSongMid))
            return null;

        var idParameter = isSongMid ? "songmid" : "songid";
        var apiUri = new Uri(
            "https://c.y.qq.com/v8/fcg-bin/fcg_play_single_song.fcg"
            + $"?{idParameter}={Uri.EscapeDataString(identifier)}"
            + "&tpl=yqq_song_detail&format=json&g_tk=5381"
            + "&loginUin=0&hostUin=0&platform=yqq&needNewCode=0");

        var (response, _) = await SendWithSafeRedirectsAsync(
            client, apiUri, cancellationToken, "application/json,text/plain;q=0.9,*/*;q=0.8");
        using (response)
        {
            if (!response.IsSuccessStatusCode
                || response.Content.Headers.ContentLength is > MaxHtmlBytes)
                return null;

            var body = await ReadLimitedAsync(response, cancellationToken);
            return ParseQqSongMetadata(body);
        }
    }

    private static bool TryGetQqSongIdentifier(Uri sourceUri, out string identifier, out bool isSongMid)
    {
        identifier = string.Empty;
        isSongMid = false;

        var pathMatch = Regex.Match(
            sourceUri.AbsolutePath,
            @"/songDetail/(?<id>[A-Za-z0-9]+)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (pathMatch.Success)
        {
            identifier = pathMatch.Groups["id"].Value;
            isSongMid = !identifier.All(char.IsDigit);
            return true;
        }

        foreach (var pair in sourceUri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length != 2) continue;

            var key = Uri.UnescapeDataString(parts[0]);
            if (!key.Equals("songid", StringComparison.OrdinalIgnoreCase)
                && !key.Equals("songmid", StringComparison.OrdinalIgnoreCase))
                continue;

            identifier = Uri.UnescapeDataString(parts[1]);
            isSongMid = key.Equals("songmid", StringComparison.OrdinalIgnoreCase)
                        || !identifier.All(char.IsDigit);
            return identifier.Length > 0
                   && identifier.Length <= 64
                   && identifier.All(char.IsLetterOrDigit);
        }

        return false;
    }

    private static QqSongMetadata? ParseQqSongMetadata(string responseBody)
    {
        var json = responseBody.Trim();
        // Be tolerant of the JSONP wrapper returned by some QQ Music edge nodes.
        var callbackStart = json.IndexOf('(');
        if (!json.StartsWith('{') && callbackStart > 0 && json.EndsWith(')'))
            json = json[(callbackStart + 1)..^1];

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.TryGetProperty("data", out var data))
                root = data;

            if (root.ValueKind == JsonValueKind.Array)
            {
                if (root.GetArrayLength() == 0) return null;
                root = root[0];
            }
            else if (root.ValueKind == JsonValueKind.Object
                     && root.TryGetProperty("songinfo", out var songInfo))
            {
                root = songInfo.ValueKind == JsonValueKind.Array && songInfo.GetArrayLength() > 0
                    ? songInfo[0]
                    : songInfo;
            }

            if (root.ValueKind != JsonValueKind.Object)
                return null;

            static string? ReadString(JsonElement element, params string[] names)
            {
                foreach (var name in names)
                {
                    if (element.TryGetProperty(name, out var value)
                        && value.ValueKind == JsonValueKind.String)
                    {
                        var text = value.GetString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(text)) return text;
                    }
                }
                return null;
            }

            var title = ReadString(root, "songname", "name", "title");
            var album = ReadString(root, "albumname");
            string? albumMid = ReadString(root, "albummid");

            if (root.TryGetProperty("album", out var albumElement)
                && albumElement.ValueKind == JsonValueKind.Object)
            {
                album ??= ReadString(albumElement, "name", "title", "albumname");
                albumMid ??= ReadString(albumElement, "mid", "albummid");
            }

            string? creator = null;
            if (root.TryGetProperty("singer", out var singers)
                && singers.ValueKind == JsonValueKind.Array)
            {
                creator = string.Join(" / ", singers.EnumerateArray()
                    .Select(singer => ReadString(singer, "name", "title"))
                    .Where(name => !string.IsNullOrWhiteSpace(name)));
            }

            var cover = !string.IsNullOrWhiteSpace(albumMid)
                && albumMid.All(char.IsLetterOrDigit)
                ? $"https://y.gtimg.cn/music/photo_new/T002R300x300M000{albumMid}.jpg"
                : null;

            return new QqSongMetadata(
                title is { Length: > 300 } ? title[..300] : title,
                creator is { Length: > 160 } ? creator[..160] : creator,
                album is { Length: > 300 } ? album[..300] : album,
                cover);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<ShareMetadataPreview?> TryResolveBilibiliVideoAsync(
        HttpClient client, Uri sourceUri, Uri pageUri, CancellationToken cancellationToken)
    {
        var bvid = Regex.Match(pageUri.AbsolutePath, @"/video/(?<id>BV[0-9A-Za-z]+)", RegexOptions.IgnoreCase)
            .Groups["id"].Value;
        var aid = Regex.Match(pageUri.AbsolutePath, @"/video/av(?<id>[0-9]+)", RegexOptions.IgnoreCase)
            .Groups["id"].Value;

        if (string.IsNullOrWhiteSpace(bvid) && string.IsNullOrWhiteSpace(aid))
            return null;

        var identifier = !string.IsNullOrWhiteSpace(bvid)
            ? $"bvid={Uri.EscapeDataString(bvid)}"
            : $"aid={Uri.EscapeDataString(aid)}";
        var apiUri = new Uri($"https://api.bilibili.com/x/web-interface/view?{identifier}");
        var (response, _) = await SendWithSafeRedirectsAsync(
            client, apiUri, cancellationToken, "application/json,text/plain;q=0.9,*/*;q=0.8");
        using (response)
        {
            if (!response.IsSuccessStatusCode
                || response.Content.Headers.ContentLength is > MaxHtmlBytes)
                return null;

            var body = await ReadLimitedAsync(response, cancellationToken);
            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object
                    || !root.TryGetProperty("code", out var code)
                    || code.ValueKind != JsonValueKind.Number
                    || !code.TryGetInt32(out var resultCode)
                    || resultCode != 0
                    || !root.TryGetProperty("data", out var data)
                    || data.ValueKind != JsonValueKind.Object)
                    return null;

                static string? ReadString(JsonElement element, string property)
                {
                    if (!element.TryGetProperty(property, out var value)
                        || value.ValueKind != JsonValueKind.String)
                        return null;
                    var text = value.GetString()?.Trim();
                    return string.IsNullOrWhiteSpace(text) ? null : text;
                }

                var title = ReadString(data, "title");
                var description = ReadString(data, "desc");
                var cover = ReadString(data, "pic");
                if (cover is not null && Uri.TryCreate(cover, UriKind.Absolute, out var coverUri))
                {
                    if (coverUri.Scheme == Uri.UriSchemeHttp)
                        coverUri = new UriBuilder(coverUri) { Scheme = Uri.UriSchemeHttps, Port = -1 }.Uri;
                    cover = (coverUri.Scheme == Uri.UriSchemeHttps
                             || coverUri.Scheme == Uri.UriSchemeHttp)
                            && string.IsNullOrEmpty(coverUri.UserInfo)
                        ? coverUri.ToString()
                        : null;
                }
                else
                {
                    cover = null;
                }

                string? creator = null;
                if (data.TryGetProperty("owner", out var owner)
                    && owner.ValueKind == JsonValueKind.Object)
                    creator = ReadString(owner, "name");

                DateTimeOffset? publishedAt = null;
                if (data.TryGetProperty("pubdate", out var pubdate)
                    && pubdate.ValueKind == JsonValueKind.Number
                    && pubdate.TryGetInt64(out var unixSeconds))
                {
                    try { publishedAt = DateTimeOffset.FromUnixTimeSeconds(unixSeconds); }
                    catch (ArgumentOutOfRangeException) { /* Ignore malformed timestamps. */ }
                }

                if (title is null && creator is null && description is null && cover is null)
                    return null;

                return new ShareMetadataPreview(
                    sourceUri.ToString(),
                    ShareContentType.Video,
                    SharePlatform.Bilibili,
                    title is { Length: > 300 } ? title[..300] : title,
                    creator is { Length: > 160 } ? creator[..160] : creator,
                    description is { Length: > 4000 } ? description[..4000] : description,
                    publishedAt,
                    cover is { Length: <= 2048 } ? cover : null,
                    true,
                    true,
                    null);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }

    private async Task<(HttpResponseMessage Response, Uri FinalUri)> SendWithSafeRedirectsAsync(
        HttpClient client, Uri initialUri, CancellationToken cancellationToken,
        string accept = "text/html,application/xhtml+xml;q=0.9")
    {
        var currentUri = initialUri;

        for (var hop = 0; hop <= 3; hop++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, currentUri);
            request.Headers.UserAgent.ParseAdd("AqLife-ShareMetadata/1.0 (+https://github.com/AQLIFE/AqLife)");
            request.Headers.Accept.ParseAdd(accept);
            if (currentUri.Host.Equals("api.bilibili.com", StringComparison.OrdinalIgnoreCase))
                request.Headers.Referrer = new Uri("https://www.bilibili.com/");

            var response = await client.SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if (!IsRedirect(response.StatusCode) || response.Headers.Location is null)
                return (response, currentUri);

            if (hop == 3 || !Uri.TryCreate(currentUri, response.Headers.Location, out var nextUri)
                || !IsAllowedPlatformUri(nextUri))
                return (response, currentUri);

            response.Dispose();
            currentUri = nextUri;
        }

        throw new InvalidOperationException("Unexpected redirect processing state.");
    }

    private static bool IsAllowedPlatformUri(Uri uri)
        => uri.IsAbsoluteUri
           && uri.Scheme == Uri.UriSchemeHttps
           && uri.IsDefaultPort
           && string.IsNullOrEmpty(uri.UserInfo)
           && IdentifyPlatform(uri.Host).Supported;

    private static ShareMetadataPreview EmptyPreview(
        Uri uri, ShareContentType contentType, SharePlatform platform, string message)
        => new(uri.ToString(), contentType, platform, null, null, null, null, null,
            true, false, message);

    private static bool IsRedirect(HttpStatusCode statusCode)
        => (int)statusCode is >= 300 and < 400;

    private static (ShareContentType ContentType, SharePlatform Platform, bool Supported)
        IdentifyPlatform(string host)
    {
        host = host.TrimEnd('.').ToLowerInvariant();

        // QQ Music song pages use several hosts. In particular, shared song URLs
        // commonly use i.y.qq.com/v8/playsong.html rather than y.qq.com.
        if (host is "y.qq.com" or "www.y.qq.com" or "i.y.qq.com" or "c.y.qq.com")
            return (ShareContentType.Music, SharePlatform.QQMusic, true);
        if (host is "music.163.com")
            return (ShareContentType.Music, SharePlatform.NeteaseMusic, true);
        if (host is "cnblogs.com" or "www.cnblogs.com")
            return (ShareContentType.Article, SharePlatform.Cnblogs, true);
        if (host is "bilibili.com" or "www.bilibili.com" or "m.bilibili.com" or "api.bilibili.com" or "b23.tv")
            return (ShareContentType.Video, SharePlatform.Bilibili, true);
        if (host is "x.com" or "www.x.com" or "twitter.com" or "www.twitter.com")
            return (ShareContentType.Video, SharePlatform.X, true);

        // Generic blogs are recognized as articles, but not fetched. Arbitrary host fetching
        // is deliberately excluded from this first implementation.
        return (ShareContentType.Article, SharePlatform.Blog, false);
    }

    private static async Task<string> ReadLimitedAsync(HttpResponseMessage response, CancellationToken ct)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];

        while (true)
        {
            var read = await stream.ReadAsync(chunk.AsMemory(0, chunk.Length), ct);
            if (read == 0) break;
            if (buffer.Length + read > MaxHtmlBytes)
                throw new InvalidDataException("来源页面超过 1 MB，已停止解析。");
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }

        var charset = response.Content.Headers.ContentType?.CharSet?.Trim('"', '\'');
        if (!string.IsNullOrWhiteSpace(charset))
        {
            try { return Encoding.GetEncoding(charset).GetString(buffer.ToArray()); }
            catch (ArgumentException) { /* Fall back to UTF-8 for an unknown charset. */ }
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private sealed record ParsedMetadata(
        string? Title,
        string? Creator,
        string? Description,
        DateTimeOffset? PublishedAt,
        string? CoverUrl)
    {
        public bool HasAnyMetadata =>
            Title is not null || Creator is not null || Description is not null
            || PublishedAt.HasValue || CoverUrl is not null;
    }

    private static class HtmlMetadata
    {
        private static readonly Regex MetaTag = new("<meta\\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex Attribute = new(
            """(?<name>[\w:-]+)\s*=\s*(?:"(?<double>[^"]*)"|'(?<single>[^']*)'|(?<bare>[^\s>]+))""",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TitleTag = new(
            """<title\b[^>]*>(?<value>.*?)</title\s*>""",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        private static readonly Regex JsonLdScript = new(
            """<script\b[^>]*type\s*=\s*["']application/ld\+json["'][^>]*>(?<json>.*?)</script\s*>""",
            RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

        public static ParsedMetadata Parse(string html, Uri pageUri, bool isCnblogs)
        {
            var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match tag in MetaTag.Matches(html))
            {
                var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (Match attribute in Attribute.Matches(tag.Value))
                {
                    var value = attribute.Groups["double"].Success ? attribute.Groups["double"].Value
                        : attribute.Groups["single"].Success ? attribute.Groups["single"].Value
                        : attribute.Groups["bare"].Value;
                    attributes[attribute.Groups["name"].Value] = WebUtility.HtmlDecode(value).Trim();
                }

                var key = attributes.GetValueOrDefault("property")
                          ?? attributes.GetValueOrDefault("name")
                          ?? attributes.GetValueOrDefault("itemprop");
                var content = attributes.GetValueOrDefault("content");
                if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(content))
                    tags[key] = content;
            }

            string? Get(params string[] keys)
            {
                foreach (var key in keys)
                    if (tags.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                        return value.Trim();
                return null;
            }

            var title = Get("og:title", "twitter:title");
            if (title is null)
            {
                var match = TitleTag.Match(html);
                if (match.Success) title = WebUtility.HtmlDecode(match.Groups["value"].Value).Trim();
            }

            var creator = Get("author", "article:author", "twitter:creator");
            if (isCnblogs)
            {
                // CNBlogs themes vary, so prefer the stable article-title anchor and
                // the author profile/post description links over page-level OG metadata.
                title = ExtractCnblogsArticleTitle(html) ?? title;
                creator = ExtractCnblogsAuthor(html) ?? creator;
            }

            var description = Get("og:description", "twitter:description", "description");
            var cover = Get("og:image", "og:image:url", "twitter:image", "twitter:image:src");
            if (Uri.TryCreate(cover, UriKind.RelativeOrAbsolute, out var coverUri))
            {
                var absoluteCoverUri = coverUri.IsAbsoluteUri ? coverUri : new Uri(pageUri, coverUri);
                cover = (absoluteCoverUri.Scheme == Uri.UriSchemeHttps
                    || absoluteCoverUri.Scheme == Uri.UriSchemeHttp)
                    && string.IsNullOrEmpty(absoluteCoverUri.UserInfo)
                    ? absoluteCoverUri.ToString()
                    : null;
            }
            else
            {
                cover = null;
            }

            DateTimeOffset? publishedAt = null;
            var published = Get("article:published_time", "datePublished", "publishdate");
            if (DateTimeOffset.TryParse(published, out var parsed))
                publishedAt = parsed;

            // JSON-LD is commonly used by blog posts and video pages where Open Graph
            // metadata omits the author or publication date.
            foreach (Match script in JsonLdScript.Matches(html))
            {
                try
                {
                    using var document = JsonDocument.Parse(script.Groups["json"].Value);
                    ReadJsonLd(document.RootElement, pageUri,
                        ref title, ref creator, ref publishedAt, ref cover);
                }
                catch (JsonException)
                {
                    // Ignore malformed structured data and continue with other metadata.
                }
            }

            return new ParsedMetadata(
                Limit(title, 300), Limit(creator, 160), Limit(description, 4000), publishedAt,
                cover is { Length: <= 2048 } ? cover : null);
        }

        private static string? ExtractCnblogsArticleTitle(string html)
        {
            // CNBlogs' standard article template uses this ID for the actual post title.
            var match = Regex.Match(
                html,
                """<a\\b(?=[^>]*\\bid\\s*=\\s*["']cb_post_title_url["'])[^>]*>(?<value>.*?)</a\\s*>""",
                RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
            if (!match.Success) return null;

            var value = Regex.Replace(match.Groups["value"].Value, "<[^>]+>", " ");
            value = WebUtility.HtmlDecode(value);
            return string.IsNullOrWhiteSpace(value) ? null : Regex.Replace(value, @"\\s+", " ").Trim();
        }

        private static string? ExtractCnblogsAuthor(string html)
        {
            // Prefer the author-name link used by common CNBlogs themes.
            var match = Regex.Match(
                html,
                """<a\\b(?=[^>]*\\bclass\\s*=\\s*["'][^"']*\\bauthor_name\\b[^"']*["'])[^>]*>(?<value>.*?)</a\\s*>""",
                RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
            if (match.Success)
                return NormalizeHtmlText(match.Groups["value"].Value);

            // Older/default themes expose the author in the post description line.
            var postDescription = Regex.Match(
                html,
                """<(?:div|span)\\b(?=[^>]*\\bclass\\s*=\\s*["'][^"']*\\bpostDesc\\b[^"']*["'])[^>]*>(?<value>.*?)</(?:div|span)\\s*>""",
                RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
            if (postDescription.Success)
            {
                var authorLink = Regex.Match(
                    postDescription.Groups["value"].Value,
                    """<a\\b(?=[^>]*\\bhref\\s*=\\s*["'][^"']*(?:home\\.cnblogs\\.com/u/|/u/)[^"']*["'])[^>]*>(?<value>.*?)</a\\s*>""",
                    RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
                if (authorLink.Success)
                    return NormalizeHtmlText(authorLink.Groups["value"].Value);
            }

            return null;
        }

        private static string? NormalizeHtmlText(string html)
        {
            var value = Regex.Replace(html, "<[^>]+>", " ");
            value = Regex.Replace(WebUtility.HtmlDecode(value), @"\\s+", " ").Trim();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static string? Limit(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var normalized = value.Trim();
            return normalized.Length <= maxLength ? normalized : normalized[..maxLength];
        }

        private static void ReadJsonLd(
            JsonElement element,
            Uri pageUri,
            ref string? title,
            ref string? creator,
            ref DateTimeOffset? publishedAt,
            ref string? cover)
        {
            if (element.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in element.EnumerateArray())
                    ReadJsonLd(item, pageUri, ref title, ref creator, ref publishedAt, ref cover);
                return;
            }

            if (element.ValueKind != JsonValueKind.Object)
                return;

            if (element.TryGetProperty("@graph", out var graph))
                ReadJsonLd(graph, pageUri, ref title, ref creator, ref publishedAt, ref cover);

            if (title is null && element.TryGetProperty("headline", out var headline)
                && headline.ValueKind == JsonValueKind.String)
                title = headline.GetString();

            if (creator is null && element.TryGetProperty("author", out var author))
                creator = ReadJsonLdAuthor(author);

            if (publishedAt is null && element.TryGetProperty("datePublished", out var date)
                && date.ValueKind == JsonValueKind.String
                && DateTimeOffset.TryParse(date.GetString(), out var parsedDate))
                publishedAt = parsedDate;

            if (cover is null && element.TryGetProperty("image", out var image))
            {
                var imageValue = image.ValueKind == JsonValueKind.String ? image.GetString()
                    : image.ValueKind == JsonValueKind.Object
                        && image.TryGetProperty("url", out var imageUrl)
                        && imageUrl.ValueKind == JsonValueKind.String ? imageUrl.GetString()
                    : null;

                if (!string.IsNullOrWhiteSpace(imageValue)
                    && Uri.TryCreate(pageUri, imageValue, out var imageUri)
                    && (imageUri.Scheme == Uri.UriSchemeHttps || imageUri.Scheme == Uri.UriSchemeHttp)
                    && string.IsNullOrEmpty(imageUri.UserInfo))
                    cover = imageUri.ToString();
            }
        }

        private static string? ReadJsonLdAuthor(JsonElement author)
        {
            if (author.ValueKind == JsonValueKind.String)
                return author.GetString();

            if (author.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in author.EnumerateArray())
                {
                    var value = ReadJsonLdAuthor(item);
                    if (!string.IsNullOrWhiteSpace(value)) return value;
                }
            }

            if (author.ValueKind == JsonValueKind.Object
                && author.TryGetProperty("name", out var name)
                && name.ValueKind == JsonValueKind.String)
                return name.GetString();

            return null;
        }
    }
}

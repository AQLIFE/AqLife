# Cloudflare R2 CORS 配置

AqLife 的浏览器直传/直读使用服务端签发的短时效 S3 Presigned URL。Presigned URL 负责授权，**不会绕过浏览器的 CORS 检查**；必须在对应 R2 Bucket 上配置 CORS。

官方文档：[Configure CORS](https://developers.cloudflare.com/r2/buckets/cors/)

## Dashboard 配置

1. 打开 Cloudflare Dashboard → **R2 object storage**。
2. 选择 AqLife 使用的 Bucket。
3. 打开 **Settings → CORS Policy → Add CORS policy**。
4. 切换到 JSON 编辑器，按实际部署域名修改下方策略并保存。

建议的起始策略：

```json
[
  {
    "AllowedOrigins": [
      "https://<你的 Web 域名>",
      "https://<你的 MGS 域名>",
      "http://localhost:<Web 开发端口>",
      "http://localhost:<MGS 开发端口>"
    ],
    "AllowedMethods": [
      "GET",
      "HEAD",
      "PUT"
    ],
    "AllowedHeaders": [
      "*"
    ],
    "ExposeHeaders": [
      "ETag",
      "Content-Length",
      "Content-Range",
      "Accept-Ranges"
    ],
    "MaxAgeSeconds": 3600
  }
]
```

注意：

- 将占位符替换为真实 Origin。Origin 只包含 scheme、host 和可选 port，不包含路径，也不要添加末尾斜杠。
- 只保留实际使用的生产/开发域名；不要把示例占位符原样保存，也不要在生产环境无必要地使用 `AllowedOrigins: ["*"]`。
- `PUT` 用于单文件 Presigned PUT 和 Multipart Part PUT；`GET` 用于签名文件读取及视频 Range 请求；`HEAD` 用于浏览器/调试工具的对象元数据检查。
- `AllowedHeaders: ["*"]` 允许浏览器在预签名请求中发送所需请求头，避免后续 SDK/浏览器差异造成预检失败。若希望收紧策略，应在浏览器网络面板确认实际请求头后逐项列出，例如 `Content-Type`、`Range`。
- `ExposeHeaders` 中的 `ETag` 便于浏览器/调试工具读取 Part PUT 响应。当前实现由 API 使用 R2 `ListParts` 获取服务端观察到的 ETag 和分片大小，再完成 Multipart；不会信任浏览器提交的 ETag 列表。
- 浏览器请求 R2 时不要附带 AqLife API 的 Cookie 或 Bearer Token；预签名 URL 本身就是短时效 bearer credential。

## Wrangler CLI

也可以使用 Wrangler 管理 CORS。Wrangler 使用自己的配置结构（与 Dashboard JSON 的字段命名不同），例如：

```json
{
  "rules": [
    {
      "allowed": {
        "origins": [
          "https://<你的 Web 域名>",
          "https://<你的 MGS 域名>"
        ],
        "methods": ["GET", "HEAD", "PUT"],
        "headers": ["*"]
      },
      "exposeHeaders": ["ETag", "Content-Length", "Content-Range", "Accept-Ranges"],
      "maxAgeSeconds": 3600
    }
  ]
}
```

应用并检查：

```bash
npx wrangler r2 bucket cors set <BUCKET_NAME> --file cors.json
npx wrangler r2 bucket cors list <BUCKET_NAME>
```

## Multipart 额外注意事项

Cloudflare R2 的 Multipart 规则要求除最后一个 Part 外，每个 Part 至少为 5 MiB，单个 Part 最大 5 GiB，最多 10,000 个 Part。视频上传前端的分片大小必须满足该约束；不能直接沿用旧 API 断点上传的 4 MiB 分片配置。当前 API 将视频 Multipart 会话元数据保存在 `FilePolicyOption.StoragePath/.r2-multipart-uploads`，会话绑定创建者账号，默认 24 小时有效。多实例部署时，该目录必须由所有 API 实例共享，否则请求可能无法找到其他实例创建的会话。用户取消上传时应用会主动调用 Abort；未完成的 Multipart 上传仍由 R2 7 天生命周期规则作为最终清理保障。

## 验证

1. 在浏览器 DevTools → Network 中检查 R2 请求的 `Origin` 是否与配置完全匹配。
2. 单文件上传应能完成 OPTIONS 预检及 PUT；预签名 GET 应能读取对象。
3. 视频读取应允许 GET Range 请求，并返回 `206 Partial Content`；浏览器需要时能读取 `Content-Range` 和 `Accept-Ranges`。
4. Multipart 每个 Part PUT 的响应应包含可由 JavaScript 读取的 `ETag`。
5. 修改 CORS 后等待规则传播；Cloudflare 文档指出传播在少数情况下可能需要约 30 秒。

如果看到 401/403，先区分签名过期/签名不匹配与真正的 CORS 错误。R2 对过期 Presigned URL 返回 403，且过期响应可能不包含 CORS 响应头，因此前端不一定能读取错误正文；应重新向 API 申请 URL。

## 参考

- [Cloudflare R2: Configure CORS](https://developers.cloudflare.com/r2/buckets/cors/)
- [Cloudflare R2: Troubleshooting](https://developers.cloudflare.com/r2/platform/troubleshooting/)
- [Cloudflare R2: Upload objects and Multipart limits](https://developers.cloudflare.com/r2/objects/upload-objects/)

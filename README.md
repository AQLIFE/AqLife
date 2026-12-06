# AqLife

AqLife 是一个基于 **.NET 8、Vue 3 和 PostgreSQL** 的 Monorepo 项目，包含后端 API、公开 Web 前端和管理端 MGS。

> 当前版本：**v1.0.2**

## 项目组成

| 模块 | 技术 | 职责 |
|---|---|---|
| API | ASP.NET Core 8、EF Core、MediatR | 业务接口、身份认证、数据访问与文件服务 |
| Web | Vue 3、TypeScript、Vite | 面向访客的公开网站与只读内容浏览 |
| MGS | Vue 3、TypeScript、Vite、Element Plus | 管理端，维护内容、账户及开发计划 |
| Database | PostgreSQL 18 | 持久化业务数据 |
| Monorepo | npm Workspaces | 管理前端应用、共享包和工程脚本 |

### 当前主要能力

- **内容与文件**：文件上传、下载、内容发布及文件分类/标签管理。
- **账户**：账户注册、认证及账户信息管理。
- **收藏**：收藏内容及其分类、标签管理。
- **开发计划**：多计划管理、任务层级、任务状态与归档。
- **任务依赖与科技树**：维护任务前置依赖，计算阻塞状态，并保存科技树节点布局。
- **前后端契约**：通过 OpenAPI 生成 TypeScript API 契约和客户端，减少手写接口定义造成的不一致。

MGS 负责管理操作；Web 面向访客提供公开内容和开发计划浏览。具体权限以 API 的认证与授权规则为准，不能仅依赖前端隐藏操作入口。

## 文件存储与传输

AqLife 使用 Cloudflare R2 作为对象存储，并采用浏览器直传/直读方式处理文件内容：

- **普通文件上传**：API 校验上传意图并签发短时效 Presigned PUT URL；浏览器将文件直接上传到 R2，随后由 API 校验对象信息、计算 SHA-256、处理去重并保存文件元数据。
- **视频上传**：使用 R2 Multipart Upload。API 创建并管理上传会话、签发分片上传 URL、查询已上传分片并完成/取消会话；浏览器直接向 R2 上传分片。
- **文件读取与下载**：先由 API 根据文件范围和当前访问者权限签发短时效 URL，再由浏览器直接从 R2 读取文件。视频可直接使用对象存储的 HTTP Range 能力进行按需加载。
- **职责边界**：API 仍负责认证授权、短时 URL 签发、文件元数据、哈希去重和 Multipart 会话管理；文件字节本身不再经过 API 代理。

### Cloudflare R2 Bucket CORS 配置（Dashboard）

**首次部署或更换 Web/MGS 域名时，必须在 AqLife 使用的 R2 Bucket 上配置 CORS。** Presigned URL 只负责对象访问授权，不会绕过浏览器的 CORS 检查；如果没有正确配置，浏览器发起的文件 PUT、GET、视频 Range 或 Multipart 分片请求可能被拦截。

使用 Cloudflare Dashboard 配置：

1. 登录 [Cloudflare Dashboard](https://dash.cloudflare.com/)。
2. 进入 **R2 object storage**，选择 AqLife 实际使用的 Bucket。
3. 打开 Bucket 的 **Settings**。
4. 找到 **CORS Policy**，点击 **Add CORS policy**。
5. 切换到 JSON 编辑器，将下面的策略复制进去。
6. 替换所有生产域名占位符，并按实际使用情况保留或删除本地开发来源，然后保存。

```json
[
  {
    "AllowedOrigins": [
      "https://<你的 Web 域名>",
      "https://<你的 MGS 域名>",
      "http://localhost:5173",
      "http://localhost:5200"
    ],
    "AllowedMethods": ["GET", "HEAD", "PUT"],
    "AllowedHeaders": ["*"],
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

配置时请注意：

- 将生产域名替换为实际站点 Origin，例如 https://web.example.com。Origin 只包含协议、域名和可选端口，不包含路径，也不要添加末尾斜杠。
- 当前仓库本地开发默认端口为 Web 5173、MGS 5200。如果部署环境不需要从本机开发服务器访问 R2，可以删除两条 localhost 来源；如果本地使用了不同端口或局域网 IP，则应改成浏览器地址栏中实际使用的 Origin。
- 只添加实际需要的来源，不建议使用通配符 * 作为生产配置。
- PUT 用于普通文件 Presigned PUT 和视频 Multipart 分片上传；GET 用于签名文件读取及视频 Range 请求；HEAD 用于对象元数据检查。
- AllowedHeaders 中的 * 允许浏览器在预签名请求中发送所需请求头，避免预检请求因请求头不在允许列表中而失败。
- 必须暴露 ETag 响应头，浏览器才能在需要时读取 Multipart 分片上传响应中的 ETag。当前服务端完成 Multipart 时会通过 R2 查询分片信息，不会信任浏览器提交的 ETag 列表。
- Content-Range 和 Accept-Ranges 用于浏览器读取视频 Range 响应相关信息；Content-Length 便于读取对象长度。
- 浏览器请求 R2 时不要附带 AqLife API 的 Cookie 或 Bearer Token；Presigned URL 本身就是短时效访问凭证。

保存后，CORS 规则通常很快生效。如果浏览器仍然报 CORS 错误，可以稍等片刻再测试，并在浏览器 DevTools → Network 中检查请求的 Origin 是否与 AllowedOrigins 完全匹配。视频按需加载应能正常发起 GET Range 请求并收到 206 Partial Content；Multipart 分片 PUT 的响应应允许 JavaScript 读取 ETag。

更多配置原理和故障排查见 [Cloudflare R2 CORS 配置说明](docs/storage/r2-cors.md)，以及 [Cloudflare 官方 CORS 文档](https://developers.cloudflare.com/r2/buckets/cors/)。

当前旧文件流预览、视频流和下载接口仍保留兼容，但已标记为 `[Obsolete]`；新代码应使用 `GET /api/File/access` 获取短时效访问 URL。旧上传接口及旧视频断点上传接口暂时保留，以支持兼容回退。

## 仓库结构

```text
AqLife/
├── apps/
│   ├── Web/                    # 公开端 Vue 应用
│   └── MGS/                    # 管理端 Vue 应用
├── services/
│   └── API/
│       ├── Web/                # ASP.NET Core 启动项目、Controllers、配置
│       ├── Application/        # 应用层组合根
│       │   ├── Abstractions/    # 跨模块契约与持久化端口
│       │   ├── Core/            # 通用应用能力
│       │   └── Modules/         # Account、Category、Corpus、Favorite、File、Plan、Tag
│       ├── Domain/             # 领域实体与领域规则
│       ├── Infrastructure/     # EF Core、文件存储等基础设施
│       ├── Shared/             # 跨层共享类型
│       ├── Extensions/         # DI 与框架扩展
│       ├── PostgreSqlMigrations/ # PostgreSQL EF Core migrations
│       └── CoreTest/           # 单元测试与集成测试
├── packages/
│   ├── api-contract/           # OpenAPI 生成的 API 类型契约
│   ├── api-client/             # 前端 API 客户端
│   ├── domain/                 # 前端共享领域类型与逻辑
│   ├── icons/                  # 共享图标
│   └── ui-shared/              # 共享 UI 能力
├── tools/
│   ├── ci/                     # CI 检查脚本
│   ├── openapi-generator/      # API 契约生成工具
│   └── scripts/                # 开发、启动及维护脚本
├── config/                     # 共享工程配置
├── package.json
└── README.md
```

## 环境要求

- Node.js 24+
- .NET SDK：仓库 `global.json` 指定 10.0.401；API 项目目标框架为 .NET 8
- PostgreSQL 18
- npm

安装前端依赖：

```bash
npm install
```

## 本地配置

### 1. 创建 PostgreSQL 数据库

例如：

```sql
CREATE DATABASE aqlife;
```

请按实际部署情况创建数据库用户并授予访问权限。

### 2. 配置 API

复制开发配置模板：

```bash
cp services/API/Web/Configurations/appsettings.Development.example.json services/API/Web/Configurations/appsettings.Development.json
```

编辑本地配置，确保数据库配置使用当前项目支持的 PostgreSQL。核心配置示例：

```json
{
  "ConnectionStrings": {
    "PostgreSQL": "Host=127.0.0.1;Port=5432;Database=aqlife;Username=YOUR_USER;Password=YOUR_PASSWORD"
  },
  "DbOption": {
    "DbType": "PostgreSQL",
    "DbVersion": "18",
    "MigrationAssembly": "PostgreSqlMigrations"
  }
}
```

将该配置合并到 `appsettings.Development.json`，并按需保留模板中的 JWT、CORS 和日志设置。不要提交本地配置、数据库密码、JWT 密钥或生产环境 Secret。

> 注意：当前仓库中的 `appsettings.Development.example.json` 仍包含旧的 MYSQL 示例字段。项目当前数据库实现只接受 `DbType=PostgreSQL`，请按上面的配置调整，不要直接使用模板中的 MYSQL 值。

API 文件存储使用 Cloudflare R2。首次运行 API 前，需要在当前电脑为该 API 项目配置以下四项 .NET User Secrets：

```bash
dotnet user-secrets set "R2:SecretKey" "YOUR_R2_SECRET_KEY" --project services/API/Web/Web.csproj
dotnet user-secrets set "R2:Endpoint" "YOUR_R2_ENDPOINT" --project services/API/Web/Web.csproj
dotnet user-secrets set "R2:BucketName" "YOUR_R2_BUCKET_NAME" --project services/API/Web/Web.csproj
dotnet user-secrets set "R2:AccessKey" "YOUR_R2_ACCESS_KEY" --project services/API/Web/Web.csproj
```

请替换为 Cloudflare R2 控制台提供的实际值。User Secrets 保存在本机用户配置目录中，不会提交到 Git；每台需要运行 API 的电脑都必须单独设置。不要将密钥写入 `appsettings*.json` 或提交到仓库。

### 3. 配置 Web 和 MGS 环境变量

Web 和 MGS 共用仓库根目录下的 `config/env` 环境配置目录（由 Vite 的 `envDir` 指定）。首次运行任一前端前，先从模板创建两个环境文件：

```bash
cp config/env/.env.example config/env/.env.dev
cp config/env/.env.example config/env/.env.prod
```

Windows PowerShell 也可以使用：

```powershell
Copy-Item config/env/.env.example config/env/.env.dev
Copy-Item config/env/.env.example config/env/.env.prod
```

模板内容如下：

```dotenv
# .env.development
VITE_API=http://192.168.0.100:5110
```

根据当前电脑的 API 地址修改 `VITE_API`。开发模式读取 `.env.dev`，Production 模式读取 `.env.prod`；两个前端应用共用这两个文件。若生产 API 使用 HTTPS 或不同域名/端口，请相应修改 `.env.prod` 中的地址，并确保前端与 API 协议一致。

Git 会跟踪 `config/env/.env.example`，但忽略本机的 `.env.dev` 和 `.env.prod`。环境文件应在每台运行前端的电脑上分别创建，不要将本机环境配置提交到仓库。

### 4. 更新数据库结构

在仓库根目录执行：

```bash
dotnet ef database update \
  --project services/API/PostgreSqlMigrations/PostgreSqlMigrations.csproj \
  --startup-project services/API/Web/Web.csproj
```

当前 PostgreSQL 迁移链以 `InitialNewBaseLinePostgreSQL` 为基线。基线之前的旧迁移不属于当前有效迁移链；新迁移应从当前基线继续生成。

已有数据库切换到新基线时，应先核对数据库结构和迁移历史，再按受控流程同步迁移记录，不要直接对已有数据重复执行初始化建表。

## 账户认证与安全

AqLife 的账户认证由 API 负责，MGS 提供账户安全管理界面。当前支持账户密码登录、GitHub 快捷登录、GitHub 账户绑定，以及可选的 TOTP 双重身份验证（2FA/MFA）。

### GitHub OAuth 应用配置

GitHub 快捷登录和账户绑定使用 **GitHub OAuth App**。需要先在 GitHub 注册 OAuth App，再将应用的 Client ID 和 Client Secret 配置到 API。

#### 1. 创建 GitHub OAuth App

1. 登录 GitHub，打开 **Settings → Developer settings → OAuth Apps**。
2. 选择 **New OAuth App**。
3. 填写应用信息：
   - **Application name**：例如 `AqLife`。
   - **Homepage URL**：填写 AqLife MGS 的站点地址，例如开发环境 `https://localhost:5200`；生产环境填写实际 MGS 地址。
   - **Authorization callback URL**：填写 API 的 OAuth 回调地址，开发环境默认是：

     `https://localhost:7110/api/Auth/github/callback`

     生产环境应填写实际 API 公网 HTTPS 地址，例如：

     `https://api.example.com/api/Auth/github/callback`

4. 创建应用后，在应用详情页获取 **Client ID**，并点击 **Generate a new client secret** 获取 **Client Secret**。

> **重要：** GitHub 中的 Authorization callback URL 必须与 API 配置的 `GitHubOAuth:CallbackUrl` 完全一致，包括协议、域名、端口和路径。生产环境应使用 HTTPS。Client Secret 只配置在 API 服务端，绝不能放入 Vue 环境变量、前端代码或提交到 Git。

#### 2. 配置 API 的 OAuth 参数

API 通过 `GitHubOAuth` 配置节读取以下参数：

| 配置项 | 作用 |
|---|---|
| `GitHubOAuth:ClientId` | GitHub OAuth App 的 Client ID |
| `GitHubOAuth:ClientSecret` | GitHub OAuth App 的 Client Secret |
| `GitHubOAuth:CallbackUrl` | GitHub 授权完成后回调的 API 地址，必须与 GitHub OAuth App 中的 Authorization callback URL 一致 |
| `GitHubOAuth:FrontendCallbackUrl` | API 完成 GitHub 身份处理后，重定向回 MGS 的前端回调地址 |

开发环境推荐使用 .NET User Secrets 保存配置。在仓库根目录执行：

```bash
dotnet user-secrets set "GitHubOAuth:ClientId" "YOUR_GITHUB_CLIENT_ID" --project services/API/Web/Web.csproj
dotnet user-secrets set "GitHubOAuth:ClientSecret" "YOUR_GITHUB_CLIENT_SECRET" --project services/API/Web/Web.csproj
dotnet user-secrets set "GitHubOAuth:CallbackUrl" "https://localhost:7110/api/Auth/github/callback" --project services/API/Web/Web.csproj
dotnet user-secrets set "GitHubOAuth:FrontendCallbackUrl" "https://localhost:5200/oauth/callback" --project services/API/Web/Web.csproj
```

请将前两项替换为 GitHub OAuth App 页面提供的真实值。若本地 API 或 MGS 使用了不同的域名、端口或协议，也要同步修改后两项，并将对应前端来源加入 `Cors:AllowedOrigins`。

生产环境不要依赖开发机的 User Secrets，应通过部署平台的 Secret 管理功能或环境变量注入。ASP.NET Core 环境变量使用双下划线映射配置层级，例如：

```dotenv
GitHubOAuth__ClientId=YOUR_GITHUB_CLIENT_ID
GitHubOAuth__ClientSecret=YOUR_GITHUB_CLIENT_SECRET
GitHubOAuth__CallbackUrl=https://api.example.com/api/Auth/github/callback
GitHubOAuth__FrontendCallbackUrl=https://mgs.example.com/oauth/callback
```

这里的 `api.example.com` 和 `mgs.example.com` 仅为示例，请替换成实际部署地址。生产环境 GitHub OAuth App 中的 Authorization callback URL 也必须设置为相同的 API 回调地址。

API 启动时会校验 Client ID、Client Secret 和两个绝对 URL；缺少必需配置或 URL 格式错误时，应用无法正常启动。

#### 3. GitHub 快捷登录流程

已绑定 GitHub 身份的用户可以在 MGS 登录页选择 GitHub 登录：

1. 前端访问 API 的 `GET /api/Auth/github/start`，API 创建登录用途的 OAuth Transaction，并重定向到 GitHub 授权页面。
2. 用户在 GitHub 确认授权。
3. GitHub 将用户浏览器重定向到 API 的 `/api/Auth/github/callback`。
4. API 校验一次性 State 和有效期，使用 PKCE verifier 交换授权码，再调用 GitHub `/user` 接口取得稳定的 GitHub 用户 ID 和登录名。
5. API 根据 GitHub 用户 ID 查找已绑定的 AqLife 账户。成功后生成一个有效期 60 秒、只能交换一次的 handoff code，并重定向到 MGS 的 `/oauth/callback`。
6. MGS 将 handoff code 提交到 `POST /api/Auth/oauth/exchange`。API 原子消费该 code，并继续执行 MFA 判断：
   - 账户未启用 MFA：返回 AqLife 登录凭证。
   - 账户已启用 MFA：返回短时 MFA Challenge，完成二次验证后才签发登录凭证。

GitHub 授权只用于确认 GitHub 身份；AqLife 使用自己的账户和 JWT。当前流程不按邮箱自动关联账户，也不会因为 GitHub 登录而自动创建 AqLife 账户。GitHub Access Token 仅用于读取 GitHub 用户身份，不会作为 AqLife 登录凭证长期保存。

#### 4. 将 GitHub 账户绑定到已有 AqLife 账户

绑定操作必须先登录 AqLife，不能通过登录流程自动创建绑定：

1. 登录 MGS，进入 **Account → Security（账户 → 安全）**。
2. 在 GitHub 快捷登录区域选择 **绑定 GitHub**。
3. 浏览器打开 GitHub 授权弹窗；用户登录 GitHub 并确认授权。
4. GitHub 回调 API。API 校验本次绑定事务，并确认当前 AqLife 账户仍然有效。
5. API 将 GitHub 的稳定用户 ID 绑定到当前 AqLife 账户；绑定完成后，弹窗通知原页面刷新绑定状态。

绑定约束：

- 一个 AqLife 账户最多绑定一个 GitHub 身份。
- 一个 GitHub 身份最多绑定一个 AqLife 账户。
- 不同账户不能绑定同一个 GitHub 身份；已有绑定也不能被另一个 GitHub 身份静默替换。
- 解绑需要输入当前 AqLife 密码。解绑入口同样位于 **Account → Security**。
- 解绑只移除 GitHub 身份关联，不会删除 AqLife 账户。

### TOTP 双重身份验证（2FA/MFA）

MFA 是账户可选的第二道登录验证。未启用 MFA 的账户仍按原有登录流程登录；启用后，无论使用 AqLife 密码还是 GitHub 快捷登录，都必须完成第二步验证。

#### 1. 绑定身份验证器

1. 使用 AqLife 账户登录 MGS，进入 **Account → Security**。
2. 在双重身份验证区域选择启用。
3. 输入当前 AqLife 密码，确认账户所有权。
4. 页面显示 TOTP 二维码和手动设置密钥。使用 Microsoft Authenticator 等兼容 TOTP 的身份验证器扫描二维码；无法扫描时，也可以手动输入密钥。
5. 在 MGS 输入身份验证器当前生成的 6 位验证码。
6. 验证通过后，MFA 正式启用，页面会一次性显示 10 条恢复码。请立即复制并妥善保存。

二维码由 MGS 在浏览器本地生成；API 返回的是标准 `otpauth://` URI 和设置密钥，不需要把密钥提交给第三方二维码生成服务。恢复码只在启用或重新生成时显示，关闭提示窗口后不能再次从服务器读取原文。

当前 TOTP 参数：

- 标准：RFC 6238。
- 算法：HMAC-SHA1。
- 验证码：6 位数字。
- 时间步长：30 秒。
- 校验窗口：当前时间步以及前后各一个时间步。
- 同一时间步的验证码不能重复使用。

#### 2. 登录时完成 MFA 验证

启用 MFA 后，密码登录和 GitHub 快捷登录都会进入相同的二次验证流程：

1. 第一阶段认证成功后，API 不会立即向前端发放 JWT，而是返回短时 Challenge。
2. MGS 跳转到 MFA 验证页面。
3. 输入身份验证器当前生成的 6 位 TOTP 验证码，或者输入一条尚未使用的恢复码。
4. API 验证成功并消费 Challenge 后，才签发 AqLife 登录凭证。

Challenge 有效期为 5 分钟，最多允许 5 次错误尝试，只能成功消费一次。Challenge ID 保存在浏览器的 `sessionStorage`，不放入 URL。MFA 验证相关接口按来源 IP 限制为每分钟最多 10 次请求。

#### 3. 恢复码、关闭 MFA 与重新生成

- **恢复码**：启用 MFA 时生成 10 条。每条只能使用一次；数据库只保存恢复码的 SHA-256 哈希，不保存可直接使用的原文。
- **查看剩余数量**：在 **Account → Security** 页面查看剩余恢复码数量，服务器不会再次返回已有恢复码原文。
- **重新生成**：输入当前 TOTP 验证码或一条未使用的恢复码进行确认。重新生成后，旧恢复码全部失效，并一次性显示新恢复码。
- **关闭 MFA**：同样需要输入当前 TOTP 验证码或一条未使用的恢复码确认。关闭后，TOTP Secret、待确认 Secret、时间步记录和恢复码均被清除。
- **丢失设备**：如果无法使用身份验证器，可使用尚未消费的恢复码登录、关闭 MFA 或重新生成恢复码。请妥善保存恢复码；如果设备和全部恢复码都丢失，目前没有自动化的管理员人工恢复流程。

#### 4. MFA 数据保护与生产部署要求

TOTP Secret 使用 ASP.NET Core Data Protection 加密后保存。API 将 Data Protection Application Name 固定为 `AqLife`，并支持通过 `DataProtection:KeysPath` 指定 Key Ring 的持久化目录。

开发环境可以使用框架默认的本机 Key Ring 存储。生产环境必须显式配置持久化目录，例如：

```dotenv
DataProtection__KeysPath=/var/lib/aqlife/data-protection-keys
```

确保 API 运行账户对该目录具有读写权限，并将目录放在不会随容器或实例重建而丢失的持久化存储中。多实例部署时，所有实例必须共享同一套 Data Protection Key Ring，并使用相同的 Application Name（当前为 `AqLife`）。应限制密钥目录访问权限并做好备份；如果丢失或更换了用于保护现有数据的密钥，已有 TOTP Secret 可能无法解密，用户将无法通过原身份验证器完成验证。

生产环境还应确保服务器时间通过 NTP 等方式保持准确，否则 TOTP 时间窗口校验可能失败。不要把 Data Protection 密钥目录、GitHub Client Secret、JWT Secret 或数据库凭证提交到仓库。

## 启动服务

在仓库根目录运行。每个服务都可以独立启动，不要求三个服务同时运行。

### 开发模式（Development + HTTP）

```bash
npm run dev:api
npm run dev:web
npm run dev:mgs
```

也可以直接运行 API：

```bash
dotnet run --project services/API/Web/Web.csproj
```

### Production 模式（HTTPS）

```bash
npm run prod:api
npm run prod:web
npm run prod:mgs
```

启动脚本会明确设置环境，不依赖终端中遗留的 `APP_ENV` 值。当前只支持 `dev` 和 `prod` 两种模式。

| 服务 | 开发模式 | Production 模式 |
|---|---|---|
| API | `http://localhost:5110` | `https://localhost:7110` |
| Web | `http://localhost:5173` | `https://localhost:5173` |
| MGS | `http://localhost:5200` | `https://localhost:5200` |

API Swagger 仅在 Development 环境开放：`http://localhost:5110/swagger`。

前端默认根据当前页面的协议和主机名推导 API 地址：HTTP 对应 API 5110，HTTPS 对应 API 7110。需要覆盖默认地址时可设置 `VITE_API`，并确保页面与 API 协议一致。

## HTTPS 与局域网访问

Production 启动脚本使用 HTTPS：

- Web 和 MGS 使用 PEM 证书。
- API 使用 PFX 证书，默认路径为仓库根目录 `.https/server.pfx`。
- 可使用 `mkcert` 为本地开发电脑及局域网地址签发证书，再用 OpenSSL 导出 PFX。

示例（在仓库根目录执行，将 IP 替换为实际开发电脑的局域网地址）：

```bash
mkdir -p .https
mkcert -install
mkcert \
  -cert-file .https/server.pem \
  -key-file .https/server-key.pem \
  localhost 127.0.0.1 ::1 192.168.0.100

openssl pkcs12 -export \
  -out .https/server.pfx \
  -inkey .https/server-key.pem \
  -in .https/server.pem
```

API 的 PFX 密码可通过 .NET User Secrets 配置：

```bash
dotnet user-secrets set "Kestrel:Certificates:Default:Path" "$(pwd)/.https/server.pfx" --project services/API/Web
dotnet user-secrets set "Kestrel:Certificates:Default:Password" "YOUR_PFX_PASSWORD" --project services/API/Web
```

也可使用环境变量 `ASPNETCORE_Kestrel__Certificates__Default__Path` 和 `ASPNETCORE_Kestrel__Certificates__Default__Password`。证书文件和密钥不应提交到仓库；mkcert 的 `rootCA-key.pem` 尤其不能分享。其他局域网设备需要单独信任签发证书的 CA 根证书。

API 的 CORS 来源通过 `Cors:AllowedOrigins` 配置。Development 环境必须配置允许来源。局域网访问时，应将前端实际访问的 IP/域名及端口加入 CORS 配置，并在防火墙中开放对应端口。mkcert 证书仅用于本地或可信局域网测试；公网生产环境应使用可信 CA 证书或由反向代理/托管平台终止 TLS。

## 常用工程命令

| 命令 | 用途 |
|---|---|
| `npm run bootstrap` | 初始化/检查 Monorepo 工程依赖 |
| `npm run generate:contract` | 生成前端 API 契约 |
| `npm run ci` | 执行完整 CI 检查 |
| `npm run ci:frontend` | 执行前端检查 |
| `npm run ci:api` | 执行 API 检查 |

前端也可以在各自 workspace 中执行 `type-check`、`build` 等脚本。具体脚本以对应应用的 `package.json` 为准。

## 架构约定

- **后端分层**：Domain 管理领域模型与规则；Application 编排用例；Infrastructure 实现数据库和文件存储；Web 提供 HTTP API。
- **数据库迁移**：使用 EF Core 与 PostgreSQL migrations 项目管理数据库结构变更。
- **前端契约**：后端 OpenAPI 定义作为 API 契约来源；生成结果维护在 `packages/api-contract`，客户端封装在 `packages/api-client`。
- **共享代码**：前端应用通过 npm Workspaces 使用 `packages/*`，避免重复维护接口类型和通用能力。
- **质量检查**：`services/API/CoreTest` 包含后端单元测试与集成测试；仓库 CI 脚本负责执行工程检查。

## 贡献与变更

修改 API 契约或 DTO 后，检查并按需重新生成前端契约；修改 EF Core 实体或模型配置后，评估并生成新的数据库迁移。提交前建议运行与改动范围对应的 CI 检查。

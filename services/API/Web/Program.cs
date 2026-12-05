using AqLife.Extensions.Application;
using AqLife.Extensions.Authentication;
using AqLife.Extensions.Configurations;
using AqLife.Extensions.Database;
using AqLife.Extensions.Exceptions;
using AqLife.Extensions.Infrastructure;
using AqLife.Extensions.Logging;
using AqLife.Extensions.Routing;
using AqLife.Extensions.SwaggerDoc;
using AqLife.Infrastructure.FileStorage;
using AqLife.Shared.Exceptions;
using AqLife.Shared.Options;
using AqLife.Web.Middlewares;
using AqLife.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddAqLifeConfiguration(builder.Environment);
builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddEnvironmentVariables();
builder.Configuration.AddCommandLine(args);

builder.Services.AddAqLifeSerilog(builder.Environment, builder.Configuration);
builder.Services.AddSwaggerGen(options => options.SchemaFilter<EnumDescriptionSchemaFilter>());
builder.Services.AddFilePolicy(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddOptions<GitHubOAuthOptions>()
    .Bind(builder.Configuration.GetSection("GitHubOAuth"))
    .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId), "GitHub OAuth ClientId is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.ClientSecret), "GitHub OAuth ClientSecret is required.")
    .Validate(options => Uri.TryCreate(options.CallbackUrl, UriKind.Absolute, out _), "GitHub OAuth CallbackUrl must be an absolute URL.")
    .Validate(options => Uri.TryCreate(options.FrontendCallbackUrl, UriKind.Absolute, out _), "GitHub OAuth FrontendCallbackUrl must be an absolute URL.");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("MfaVerification", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddHttpClient();
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("AqLife");
var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}
builder.Services.AddSingleton<TotpMfaService>();
builder.Services.AddScoped<MfaLoginService>();
builder.Services.AddApplication();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddInfrastructure(builder.Environment);
builder.Services.AddGlobalExceptionPolicy<BaseExceptionHandler>();
builder.Services.AddRouteAdapter();

builder.Services.AddSingleton<FileExtensionContentTypeProvider>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<FileUploadFilter>();

var configuredCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (builder.Environment.IsDevelopment() && configuredCorsOrigins.Length == 0)
{
    throw new ConfigurationNotFoundException("未找到 Cors:AllowedOrigins 配置");
}

if (configuredCorsOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AqLifeAllowSpecificOrigins", policy =>
            policy.WithOrigins(configuredCorsOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials()
                .WithExposedHeaders("Authorization", "Content-Range", "Accept-Ranges"));
    });
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseRouting();
app.CheckDatabaseConnection();
await app.OutputKeyAsync();
if (configuredCorsOrigins.Length > 0)
{
    app.UseCors("AqLifeAllowSpecificOrigins");
}
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(options => options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1);
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();

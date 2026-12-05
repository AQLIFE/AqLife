using System.Text.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using AqLife.Application.File.Service;
using AqLife.Shared.Exceptions;
using MediatR;
using Microsoft.AspNetCore.DataProtection;

namespace AqLife.Application.File.Upload;

public sealed class CompleteDirectUploadHandler(
    IDataProtectionProvider dataProtectionProvider,
    FileWriter fileWriter)
    : IRequestHandler<CompleteDirectUploadCommand, Guid>
{
    public async Task<Guid> Handle(CompleteDirectUploadCommand request, CancellationToken ct)
    {
        if (request.AccountId == Guid.Empty || string.IsNullOrWhiteSpace(request.UploadToken))
            throw new RequestCheckException("无效的直传上传凭证。");

        var protector = dataProtectionProvider
            .CreateProtector("AqLife.File.DirectUpload.v1")
            .ToTimeLimitedDataProtector();

        DirectUploadPayload? payload;
        try
        {
            var json = protector.Unprotect(request.UploadToken);
            payload = JsonSerializer.Deserialize<DirectUploadPayload>(json);
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            throw new RequestCheckException("上传凭证无效或已过期。");
        }

        if (payload is null
            || payload.AccountId != request.AccountId
            || payload.Uid == Guid.Empty
            || string.IsNullOrWhiteSpace(payload.StorageKey)
            || payload.FileSize <= 0)
            throw new RequestCheckException("上传凭证与当前用户或文件不匹配。");

        return await fileWriter.WriteDirectAsync(payload, ct);
    }
}

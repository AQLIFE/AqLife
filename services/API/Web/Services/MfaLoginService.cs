using AqLife.Application.Abstractions.Authentication;
using AqLife.Domain.Entities;
using AqLife.Infrastructure.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace AqLife.Web.Services;

public sealed record AuthLoginResponse(string? AccessToken, bool ChallengeRequired, string? ChallengeId);

public sealed class MfaLoginService(
    AppStorage storage,
    ITokenProvider<AccountEntity> tokenProvider)
{
    public async Task<AuthLoginResponse> CreateAsync(AccountEntity account, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await storage.MfaChallenges
            .Where(item => item.ExpiresAt < now.AddDays(-1) ||
                           (item.ConsumedAt != null && item.ConsumedAt < now.AddDays(-1)))
            .ExecuteDeleteAsync(ct);

        var settings = await storage.AccountMfa.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AccountUID == account.UID && item.Enabled, ct);
        if (settings is null)
            return new AuthLoginResponse(tokenProvider.CreateToken(account), false, null);

        var challengeId = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        storage.MfaChallenges.Add(new MfaChallengeEntity
        {
            ChallengeHash = Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(challengeId))),
            AccountUID = account.UID,
            ExpiresAt = now.AddMinutes(5)
        });
        await storage.SaveChangesAsync(ct);

        return new AuthLoginResponse(null, true, challengeId);
    }
}

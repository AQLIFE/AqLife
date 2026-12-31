using AqLife.Application.Abstractions.Authentication;
using AqLife.Domain.Entities;
using AqLife.Infrastructure.Persistence;
using AqLife.Shared.Options;
using AqLife.Shared.Tools;
using AqLife.Shared.Utils;
using AqLife.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AqLife.Web.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class AuthController(
    AppStorage storage,
    IHttpClientFactory httpClientFactory,
    IOptions<GitHubOAuthOptions> options,
    ITokenProvider<AccountEntity> tokenProvider,
    TotpMfaService totpMfa) : ControllerBase
{
    private const string GitHubProvider = "GitHub";
    private readonly GitHubOAuthOptions _options = options.Value;

    [HttpGet("mfa/status")]
    [Authorize]
    public async Task<IActionResult> MfaStatus(CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();

        var settings = await storage.AccountMfa.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AccountUID == accountUid, ct);
        List<string> recoveryCodes = settings is null
            ? new List<string>()
            : JsonSerializer.Deserialize<List<string>>(settings.RecoveryCodesJson) ?? new List<string>();

        return Ok(new
        {
            Enabled = settings?.Enabled == true,
            RecoveryCodesRemaining = settings?.Enabled == true ? recoveryCodes.Count : 0
        });
    }

    [HttpPost("mfa/setup")]
    [Authorize]
    public async Task<IActionResult> SetupMfa(
        [FromBody] MfaSetupRequest request,
        CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();

        var account = await storage.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(item => item.UID == accountUid && item.IsValid, ct);
        if (account is null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Password) ||
            !CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(account.LoginPasswordHash),
                Convert.FromHexString(FastHash.GetSha256Hash(request.Password))))
            return BadRequest(new { Error = "invalid_password" });

        var settings = await storage.AccountMfa
            .SingleOrDefaultAsync(item => item.AccountUID == accountUid, ct);
        if (settings?.Enabled == true)
            return Conflict(new { Error = "mfa_already_enabled" });

        var secret = totpMfa.GenerateSecret();
        if (settings is null)
        {
            settings = new AccountMfaEntity { AccountUID = accountUid.Value };
            storage.AccountMfa.Add(settings);
        }

        settings.PendingSecretProtected = totpMfa.ProtectSecret(secret);
        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await storage.SaveChangesAsync(ct);

        return Ok(new
        {
            Secret = secret,
            OtpauthUri = totpMfa.BuildOtpAuthUri(account.LoginName, secret),
            AccountName = account.LoginName
        });
    }

    [HttpPost("mfa/enable")]
    [Authorize]
    [EnableRateLimiting("MfaVerification")]
    public async Task<IActionResult> EnableMfa(
        [FromBody] MfaCodeRequest request,
        CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();

        var settings = await storage.AccountMfa
            .SingleOrDefaultAsync(item => item.AccountUID == accountUid, ct);
        if (settings?.PendingSecretProtected is null || settings.Enabled)
            return Conflict(new { Error = "mfa_setup_not_started" });

        var secret = totpMfa.UnprotectSecret(settings.PendingSecretProtected);
        if (!totpMfa.TryVerifyCode(secret, request.Code, DateTimeOffset.UtcNow, out var step))
            return BadRequest(new { Error = "invalid_totp_code" });

        var recoveryCodes = totpMfa.GenerateRecoveryCodes();
        settings.SecretProtected = settings.PendingSecretProtected;
        settings.PendingSecretProtected = null;
        settings.Enabled = true;
        settings.LastTotpStep = step;
        settings.RecoveryCodesJson = JsonSerializer.Serialize(
            recoveryCodes.Select(TotpMfaService.HashRecoveryCode));
        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await storage.SaveChangesAsync(ct);

        return Ok(new { RecoveryCodes = recoveryCodes });
    }

    [HttpPost("mfa/disable")]
    [Authorize]
    [EnableRateLimiting("MfaVerification")]
    public async Task<IActionResult> DisableMfa(
        [FromBody] MfaCodeRequest request,
        CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.Code))
            return BadRequest();

        await using var transaction = await storage.Database.BeginTransactionAsync(ct);
        if (!await ConsumeMfaFactorAsync(accountUid.Value, request.Code, ct))
            return Unauthorized(new { Error = "invalid_mfa_code" });

        var settings = await storage.AccountMfa
            .SingleAsync(item => item.AccountUID == accountUid, ct);
        settings.Enabled = false;
        settings.SecretProtected = null;
        settings.PendingSecretProtected = null;
        settings.LastTotpStep = null;
        settings.RecoveryCodesJson = "[]";
        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await storage.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return NoContent();
    }

    [HttpPost("mfa/recovery-codes/regenerate")]
    [Authorize]
    [EnableRateLimiting("MfaVerification")]
    public async Task<IActionResult> RegenerateRecoveryCodes(
        [FromBody] MfaCodeRequest request,
        CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();

        await using var transaction = await storage.Database.BeginTransactionAsync(ct);
        if (!await ConsumeMfaFactorAsync(accountUid.Value, request.Code, ct))
            return Unauthorized(new { Error = "invalid_mfa_code" });

        var recoveryCodes = totpMfa.GenerateRecoveryCodes();
        var settings = await storage.AccountMfa
            .SingleAsync(item => item.AccountUID == accountUid, ct);
        settings.RecoveryCodesJson = JsonSerializer.Serialize(
            recoveryCodes.Select(TotpMfaService.HashRecoveryCode));
        settings.UpdatedAt = DateTimeOffset.UtcNow;
        await storage.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Ok(new { RecoveryCodes = recoveryCodes });
    }

    [HttpPost("mfa/verify")]
    [AllowAnonymous]
    [EnableRateLimiting("MfaVerification")]
    public async Task<ActionResult<AuthLoginResponse>> VerifyMfaChallenge(
        [FromBody] MfaChallengeRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.ChallengeId) || string.IsNullOrWhiteSpace(request.Code))
            return BadRequest();

        var now = DateTimeOffset.UtcNow;
        var challengeHash = Hash(request.ChallengeId);
        var challenge = await storage.MfaChallenges.AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.ChallengeHash == challengeHash &&
                item.ConsumedAt == null &&
                item.ExpiresAt > now &&
                item.Attempts < 5, ct);
        if (challenge is null)
            return Unauthorized(new { Error = "mfa_challenge_invalid_or_expired" });

        await using var transaction = await storage.Database.BeginTransactionAsync(ct);
        if (!await ConsumeMfaFactorAsync(challenge.AccountUID, request.Code, ct))
        {
            await transaction.RollbackAsync(ct);
            await IncrementMfaChallengeAttemptAsync(challenge.UID, now, ct);
            return Unauthorized(new { Error = "invalid_mfa_code" });
        }

        var consumed = await storage.MfaChallenges
            .Where(item => item.UID == challenge.UID &&
                           item.ConsumedAt == null &&
                           item.ExpiresAt > now &&
                           item.Attempts < 5)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.ConsumedAt, now), ct);
        if (consumed != 1)
            return Unauthorized(new { Error = "mfa_challenge_already_used" });

        var account = await storage.Accounts
            .SingleOrDefaultAsync(item => item.UID == challenge.AccountUID && item.IsValid, ct);
        if (account is null)
            return Unauthorized();

        await transaction.CommitAsync(ct);
        return Ok(new AuthLoginResponse(tokenProvider.CreateToken(account), false, null));
    }

    private async Task<bool> ConsumeMfaFactorAsync(
        Guid accountUid,
        string code,
        CancellationToken ct)
    {
        var settings = await storage.AccountMfa.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AccountUID == accountUid && item.Enabled, ct);
        if (settings is null)
            return false;

        if (settings.SecretProtected is not null)
        {
            var secret = totpMfa.UnprotectSecret(settings.SecretProtected);
            if (totpMfa.TryVerifyCode(secret, code, DateTimeOffset.UtcNow, out var step))
            {
                if (settings.LastTotpStep is long lastAcceptedStep && step <= lastAcceptedStep)
                    return false;

                var query = storage.AccountMfa.Where(item =>
                    item.AccountUID == accountUid && item.Enabled);
                query = settings.LastTotpStep is long lastStep
                    ? query.Where(item => item.LastTotpStep == lastStep)
                    : query.Where(item => item.LastTotpStep == null);

                return await query.ExecuteUpdateAsync(update => update
                    .SetProperty(item => item.LastTotpStep, step)
                    .SetProperty(item => item.UpdatedAt, DateTimeOffset.UtcNow), ct) == 1;
            }
        }

        var recoveryHash = TotpMfaService.HashRecoveryCode(code);
        var hashes = JsonSerializer.Deserialize<List<string>>(settings.RecoveryCodesJson) ?? [];
        if (!hashes.Contains(recoveryHash, StringComparer.Ordinal))
            return false;

        var updatedJson = JsonSerializer.Serialize(
            hashes.Where(hash => !string.Equals(hash, recoveryHash, StringComparison.Ordinal)));
        return await storage.AccountMfa
            .Where(item => item.AccountUID == accountUid &&
                           item.Enabled &&
                           item.RecoveryCodesJson == settings.RecoveryCodesJson)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.RecoveryCodesJson, updatedJson)
                .SetProperty(item => item.UpdatedAt, DateTimeOffset.UtcNow), ct) == 1;
    }

    private async Task IncrementMfaChallengeAttemptAsync(
        Guid challengeUid,
        DateTimeOffset now,
        CancellationToken ct)
    {
        await storage.MfaChallenges
            .Where(item => item.UID == challengeUid &&
                           item.ConsumedAt == null &&
                           item.ExpiresAt > now &&
                           item.Attempts < 5)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.Attempts, item => item.Attempts + 1), ct);
    }

    [HttpGet("github/status")]
    [Authorize]
    public async Task<IActionResult> GitHubStatus(CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();

        var link = await storage.ExternalLogins
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.AccountUID == accountUid &&
                item.Provider == GitHubProvider, ct);

        return Ok(new
        {
            IsLinked = link is not null,
            Login = link?.ProviderLogin
        });
    }

    [HttpDelete("github/link")]
    [Authorize]
    public async Task<IActionResult> UnlinkGitHub(
        [FromBody] OAuthUnlinkRequest request,
        CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty)
            return Unauthorized();

        var account = await storage.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.UID == accountUid && item.IsValid, ct);

        if (account is null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(account.LoginPasswordHash))
            return BadRequest(new { Error = "invalid_password" });

        var suppliedHash = FastHash.GetSha256Hash(request.Password);
        var passwordMatches = CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(account.LoginPasswordHash),
            Convert.FromHexString(suppliedHash));

        if (!passwordMatches)
            return BadRequest(new { Error = "invalid_password" });

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await storage.Database.BeginTransactionAsync(ct);

        // Cancel link attempts that have not reached the callback yet.
        await storage.OAuthTransactions
            .Where(item =>
                item.Purpose == "link" &&
                item.AccountUID == accountUid &&
                item.ConsumedAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.ConsumedAt, now), ct);

        // Delete only the current account's GitHub identity; the AqLife account remains intact.
        await storage.ExternalLogins
            .Where(item =>
                item.AccountUID == accountUid &&
                item.Provider == GitHubProvider)
            .ExecuteDeleteAsync(ct);

        await transaction.CommitAsync(ct);
        return NoContent();
    }

    [HttpGet("github/start")]
    [AllowAnonymous]
    public async Task<IActionResult> StartGitHub(CancellationToken ct)
    {
        var authorizationUrl = await CreateAuthorizationUrlAsync("login", null, ct);
        return Redirect(authorizationUrl);
    }

    [HttpPost("github/link/start")]
    [Authorize]
    public async Task<IActionResult> StartGitHubLink(CancellationToken ct)
    {
        var accountUid = User.TryGetAccountId();
        if (accountUid is null || accountUid == Guid.Empty ||
            !await storage.Accounts.AnyAsync(
                account => account.UID == accountUid && account.IsValid, ct))
            return Unauthorized();

        var authorizationUrl = await CreateAuthorizationUrlAsync("link", accountUid, ct);
        return Ok(new { AuthorizationUrl = authorizationUrl });
    }

    private async Task<string> CreateAuthorizationUrlAsync(
        string purpose,
        Guid? accountUid,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await storage.OAuthTransactions
            .Where(item => item.ExpiresAt < now.AddDays(-1))
            .ExecuteDeleteAsync(ct);
        await storage.OAuthHandoffs
            .Where(item => item.ExpiresAt < now.AddDays(-1))
            .ExecuteDeleteAsync(ct);

        var state = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var verifier = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var challenge = WebEncoders.Base64UrlEncode(
            SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        storage.OAuthTransactions.Add(new OAuthTransactionEntity
        {
            StateHash = Hash(state),
            CodeVerifier = verifier,
            Purpose = purpose,
            AccountUID = accountUid,
            ExpiresAt = now.AddMinutes(10)
        });
        await storage.SaveChangesAsync(ct);

        return QueryHelpers.AddQueryString(
            "https://github.com/login/oauth/authorize",
            new Dictionary<string, string?>
            {
                ["client_id"] = _options.ClientId,
                ["redirect_uri"] = _options.CallbackUrl,
                ["state"] = state,
                ["code_challenge"] = challenge,
                ["code_challenge_method"] = "S256"
            });
    }

    [HttpGet("github/callback")]
    [AllowAnonymous]
    public async Task<IActionResult> GitHubCallback(
        [FromQuery] string? code,
        [FromQuery] string? state,
        [FromQuery] string? error,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(error))
            return RedirectToFrontend(("error", "github_authorization_denied"));

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
            return RedirectToFrontend(("error", "invalid_callback"));

        var now = DateTimeOffset.UtcNow;
        var transaction = await storage.OAuthTransactions
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.StateHash == Hash(state) &&
                item.ConsumedAt == null &&
                item.ExpiresAt > now, ct);

        if (transaction is null)
            return RedirectToFrontend(("error", "invalid_or_expired_state"));

        var consumed = await storage.OAuthTransactions
            .Where(item => item.UID == transaction.UID &&
                           item.ConsumedAt == null &&
                           item.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.ConsumedAt, now), ct);

        if (consumed != 1)
            return RedirectToFrontend(("error", "invalid_or_expired_state"));

        try
        {
            var accessToken = await ExchangeGitHubCodeAsync(code, transaction.CodeVerifier, ct);
            var githubUser = await GetGitHubUserAsync(accessToken, ct);
            var providerUserId = githubUser.Id.ToString();

            if (transaction.Purpose == "link")
            {
                if (transaction.AccountUID is not Guid accountUid)
                    return RedirectToFrontend(("error", "invalid_link_transaction"));

                var account = await storage.Accounts
                    .SingleOrDefaultAsync(item => item.UID == accountUid && item.IsValid, ct);
                if (account is null)
                    return RedirectToFrontend(("error", "account_unavailable"));

                var existingIdentity = await storage.ExternalLogins
                    .SingleOrDefaultAsync(item =>
                        item.Provider == GitHubProvider &&
                        item.ProviderUserId == providerUserId, ct);

                if (existingIdentity is not null && existingIdentity.AccountUID != accountUid)
                    return RedirectToFrontend(("error", "github_identity_already_linked"));

                var existingAccountLink = await storage.ExternalLogins
                    .SingleOrDefaultAsync(item =>
                        item.AccountUID == accountUid &&
                        item.Provider == GitHubProvider, ct);

                if (existingAccountLink is not null &&
                    existingAccountLink.ProviderUserId != providerUserId)
                    return RedirectToFrontend(("error", "account_already_has_github"));

                if (existingIdentity is null)
                {
                    storage.ExternalLogins.Add(new ExternalLoginEntity
                    {
                        AccountUID = accountUid,
                        Provider = GitHubProvider,
                        ProviderUserId = providerUserId,
                        ProviderLogin = githubUser.Login,
                        LastUsedAt = now
                    });
                }
                else
                {
                    existingIdentity.ProviderLogin = githubUser.Login;
                    existingIdentity.LastUsedAt = now;
                }

                await storage.SaveChangesAsync(ct);
                return RedirectToFrontend(("linked", "1"));
            }

            var externalLogin = await storage.ExternalLogins
                .SingleOrDefaultAsync(item =>
                    item.Provider == GitHubProvider &&
                    item.ProviderUserId == providerUserId, ct);

            if (externalLogin is null)
                return RedirectToFrontend(("error", "github_not_linked"));

            var linkedAccount = await storage.Accounts
                .SingleOrDefaultAsync(item =>
                    item.UID == externalLogin.AccountUID && item.IsValid, ct);

            if (linkedAccount is null)
                return RedirectToFrontend(("error", "account_unavailable"));

            externalLogin.ProviderLogin = githubUser.Login;
            externalLogin.LastUsedAt = now;

            var handoffCode = WebEncoders.Base64UrlEncode(
                RandomNumberGenerator.GetBytes(32));
            storage.OAuthHandoffs.Add(new OAuthHandoffEntity
            {
                CodeHash = Hash(handoffCode),
                AccountUID = linkedAccount.UID,
                ExpiresAt = now.AddSeconds(60)
            });
            await storage.SaveChangesAsync(ct);

            return RedirectToFrontend(("code", handoffCode));
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            return RedirectToFrontend(("error", "github_authentication_failed"));
        }
    }

    [HttpPost("oauth/exchange")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthLoginResponse>> ExchangeHandoff(
        [FromBody] OAuthExchangeRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            return BadRequest();

        var now = DateTimeOffset.UtcNow;
        var handoff = await storage.OAuthHandoffs
            .AsNoTracking()
            .SingleOrDefaultAsync(item =>
                item.CodeHash == Hash(request.Code) &&
                item.ConsumedAt == null &&
                item.ExpiresAt > now, ct);

        if (handoff is null)
            return Unauthorized();

        var consumed = await storage.OAuthHandoffs
            .Where(item => item.UID == handoff.UID &&
                           item.ConsumedAt == null &&
                           item.ExpiresAt > now)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.ConsumedAt, now), ct);

        if (consumed != 1)
            return Unauthorized();

        var account = await storage.Accounts
            .SingleOrDefaultAsync(item => item.UID == handoff.AccountUID && item.IsValid, ct);

        if (account is null)
            return Unauthorized();

        // GitHub has already authenticated the external identity. Keep the optional
        // account TOTP challenge on password login only; it must not block OAuth sign-in.
        return Ok(new AuthLoginResponse(tokenProvider.CreateToken(account), false, null));
    }

    private async Task<string> ExchangeGitHubCodeAsync(
        string code,
        string codeVerifier,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://github.com/login/oauth/access_token")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _options.ClientId,
                ["client_secret"] = _options.ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = _options.CallbackUrl,
                ["code_verifier"] = codeVerifier
            })
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await httpClientFactory.CreateClient().SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (!document.RootElement.TryGetProperty("access_token", out var token) ||
            string.IsNullOrWhiteSpace(token.GetString()))
            throw new InvalidOperationException("GitHub did not return an access token.");

        return token.GetString()!;
    }

    private async Task<GitHubUserResponse> GetGitHubUserAsync(
        string accessToken,
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/user");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Headers.UserAgent.ParseAdd("AqLife-OAuth");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        using var response = await httpClientFactory.CreateClient().SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<GitHubUserResponse>(cancellationToken: ct)
            ?? throw new JsonException("GitHub returned an empty user response.");
    }

    private IActionResult RedirectToFrontend(params (string Key, string Value)[] query)
    {
        var parameters = query.ToDictionary(item => item.Key, item => (string?)item.Value);
        return Redirect(QueryHelpers.AddQueryString(_options.FrontendCallbackUrl, parameters));
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public sealed record OAuthUnlinkRequest(string Password);
    public sealed record OAuthExchangeRequest(string Code);
    public sealed record MfaSetupRequest(string Password);
    public sealed record MfaCodeRequest(string Code);
    public sealed record MfaChallengeRequest(string ChallengeId, string Code);

    private sealed record GitHubUserResponse(long Id, string Login);
}

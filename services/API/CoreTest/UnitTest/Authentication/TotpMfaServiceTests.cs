using AqLife.Web.Services;
using Microsoft.AspNetCore.DataProtection;

namespace AqLife.CoreTest.UnitTest.Authentication;

public sealed class TotpMfaServiceTests
{
    private static TotpMfaService CreateService()
    {
        var keyDirectory = new DirectoryInfo(
            Path.Combine(Path.GetTempPath(), $"aqlife-mfa-tests-{Guid.NewGuid():N}"));
        keyDirectory.Create();
        return new TotpMfaService(DataProtectionProvider.Create(keyDirectory));
    }

    [Fact]
    public void TryVerifyCode_ShouldMatchRfc6238Sha1TestVector()
    {
        var service = CreateService();
        const string secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

        var valid = service.TryVerifyCode(
            secret,
            "287082",
            DateTimeOffset.FromUnixTimeSeconds(59),
            out var matchedStep);

        Assert.True(valid);
        Assert.Equal(1, matchedStep);
    }

    [Fact]
    public void TryVerifyCode_ShouldRejectInvalidCode()
    {
        var service = CreateService();
        const string secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

        var valid = service.TryVerifyCode(
            secret,
            "000000",
            DateTimeOffset.FromUnixTimeSeconds(59),
            out _);

        Assert.False(valid);
    }

    [Fact]
    public void ProtectedSecret_ShouldRoundTrip()
    {
        var service = CreateService();
        var secret = service.GenerateSecret();

        var protectedSecret = service.ProtectSecret(secret);

        Assert.NotEqual(secret, protectedSecret);
        Assert.Equal(secret, service.UnprotectSecret(protectedSecret));
        Assert.Equal(32, secret.Length);
    }

    [Fact]
    public void RecoveryCodeHash_ShouldIgnoreFormattingAndCase()
    {
        var first = TotpMfaService.HashRecoveryCode("abcd-1234-efgh-5678");
        var second = TotpMfaService.HashRecoveryCode("ABCD1234EFGH5678");

        Assert.Equal(first, second);
    }
}

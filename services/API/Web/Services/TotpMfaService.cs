using Microsoft.AspNetCore.DataProtection;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace AqLife.Web.Services;

public sealed class TotpMfaService
{
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
    private readonly IDataProtector _protector;

    public TotpMfaService(IDataProtectionProvider protectionProvider)
    {
        _protector = protectionProvider.CreateProtector("AqLife.Auth.TotpSecret.v1");
    }

    public string GenerateSecret()
        => EncodeBase32(RandomNumberGenerator.GetBytes(20));

    public string ProtectSecret(string secret)
        => _protector.Protect(secret);

    public string UnprotectSecret(string protectedSecret)
        => _protector.Unprotect(protectedSecret);

    public string BuildOtpAuthUri(string accountName, string secret)
    {
        var label = Uri.EscapeDataString($"AqLife:{accountName}");
        var issuer = Uri.EscapeDataString("AqLife");
        return $"otpauth://totp/{label}?secret={secret}&issuer={issuer}&algorithm=SHA1&digits=6&period=30";
    }

    public bool TryVerifyCode(
        string secret,
        string? code,
        DateTimeOffset now,
        out long matchedStep)
    {
        matchedStep = -1;
        if (string.IsNullOrWhiteSpace(code))
            return false;

        var normalizedCode = code.Trim();
        if (normalizedCode.Length != 6 || normalizedCode.Any(character => character is < '0' or > '9'))
            return false;

        var currentStep = now.ToUnixTimeSeconds() / 30;
        var supplied = Encoding.ASCII.GetBytes(normalizedCode);
        var secretBytes = DecodeBase32(secret);

        for (var offset = -1; offset <= 1; offset++)
        {
            var step = currentStep + offset;
            if (step < 0) continue;

            var expected = Encoding.ASCII.GetBytes(GenerateCode(secretBytes, step));
            if (CryptographicOperations.FixedTimeEquals(supplied, expected))
            {
                matchedStep = step;
                return true;
            }
        }

        return false;
    }

    public IReadOnlyList<string> GenerateRecoveryCodes(int count = 10)
        => Enumerable.Range(0, count)
            .Select(_ =>
            {
                var value = EncodeBase32(RandomNumberGenerator.GetBytes(10));
                return string.Join("-", Enumerable.Range(0, 4).Select(index => value.Substring(index * 4, 4)));
            })
            .ToArray();

    public static string HashRecoveryCode(string code)
    {
        var normalized = new string(code
            .Where(character => character is not '-' and not ' ' and not '\t')
            .Select(char.ToUpperInvariant)
            .ToArray());
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));
    }

    public static string NormalizeRecoveryCode(string code)
        => new(code
            .Where(character => character is not '-' and not ' ' and not '\t')
            .Select(char.ToUpperInvariant)
            .ToArray());

    private static string GenerateCode(byte[] secret, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);

        using var hmac = new HMACSHA1(secret);
        var hash = hmac.ComputeHash(counter.ToArray());
        var offset = hash[^1] & 0x0F;
        var binary =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        return (binary % 1_000_000).ToString("D6");
    }

    private static string EncodeBase32(byte[] data)
    {
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        var buffer = 0;
        var bitsLeft = 0;

        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                result.Append(Base32Alphabet[(buffer >> (bitsLeft - 5)) & 31]);
                bitsLeft -= 5;
            }
        }

        if (bitsLeft > 0)
            result.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 31]);

        return result.ToString();
    }

    private static byte[] DecodeBase32(string value)
    {
        var result = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;

        foreach (var character in value.TrimEnd('=').ToUpperInvariant())
        {
            var index = Base32Alphabet.IndexOf(character);
            if (index < 0)
                throw new FormatException("Invalid Base32 TOTP secret.");

            buffer = (buffer << 5) | index;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                result.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                bitsLeft -= 8;
            }
        }

        return result.ToArray();
    }
}

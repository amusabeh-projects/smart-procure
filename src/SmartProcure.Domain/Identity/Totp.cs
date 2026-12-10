using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace SmartProcure.Domain.Identity;

/// <summary>
/// Time-based one-time passwords (RFC 6238: HMAC-SHA1, 30-second steps, 6 digits), as used by Google and
/// Microsoft Authenticator. A code is accepted one step early or late for clock drift, and never twice.
/// </summary>
public static class Totp
{
    public const int Digits = 6;
    public const int StepSeconds = 30;
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static byte[] NewSecret() => RandomNumberGenerator.GetBytes(20);

    public static long StepAt(DateTime utc) => new DateTimeOffset(utc, TimeSpan.Zero).ToUnixTimeSeconds() / StepSeconds;

    public static string CodeAt(byte[] secret, long step, int digits = Digits)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        Span<byte> hash = stackalloc byte[20];
        HMACSHA1.HashData(secret, counter, hash);
        var offset = hash[^1] & 0x0F;
        var binary = BinaryPrimitives.ReadInt32BigEndian(hash.Slice(offset, 4)) & 0x7FFFFFFF;
        var modulo = (int)Math.Pow(10, digits);
        return (binary % modulo).ToString(new string('0', digits), System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>The step the code belongs to, or null. Steps at or before <paramref name="lastUsedStep"/> are refused (no replay).</summary>
    public static long? Match(byte[] secret, string? code, DateTime now, long? lastUsedStep)
    {
        var candidate = new string((code ?? "").Where(char.IsAsciiDigit).ToArray());
        if (candidate.Length != Digits) return null;
        var current = StepAt(now);
        for (var drift = -1; drift <= 1; drift++)
        {
            var step = current + drift;
            if (lastUsedStep is { } last && step <= last) continue;
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(CodeAt(secret, step)), Encoding.ASCII.GetBytes(candidate)))
            {
                return step;
            }
        }
        return null;
    }

    /// <summary>The otpauth:// link an authenticator app reads from a QR code.</summary>
    public static string SetupUri(string issuer, string accountName, byte[] secret) =>
        $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(accountName)}" +
        $"?secret={ToBase32(secret)}&issuer={Uri.EscapeDataString(issuer)}&algorithm=SHA1&digits={Digits}&period={StepSeconds}";

    public static string ToBase32(byte[] data)
    {
        var output = new StringBuilder((data.Length + 4) / 5 * 8);
        int buffer = 0, bits = 0;
        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bits += 8;
            while (bits >= 5)
            {
                output.Append(Base32Alphabet[(buffer >> (bits - 5)) & 31]);
                bits -= 5;
            }
        }
        if (bits > 0) output.Append(Base32Alphabet[(buffer << (5 - bits)) & 31]);
        return output.ToString();
    }

    public static byte[] FromBase32(string text)
    {
        var clean = text.Trim().TrimEnd('=').ToUpperInvariant();
        var output = new List<byte>(clean.Length * 5 / 8);
        int buffer = 0, bits = 0;
        foreach (var c in clean)
        {
            var value = Base32Alphabet.IndexOf(c, StringComparison.Ordinal);
            if (value < 0) throw new FormatException("Not a base32 string.");
            buffer = (buffer << 5) | value;
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)((buffer >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }
        return output.ToArray();
    }
}

/// <summary>The 10 one-time recovery codes shown once when MFA is turned on, formatted xxxx-xxxx.</summary>
public static class RecoveryCodes
{
    public const int Count = 10;
    private const string Alphabet = "abcdefghjkmnpqrstuvwxyz23456789"; // no 0/o, 1/l/i

    public static IReadOnlyList<string> Generate() =>
        Enumerable.Range(0, Count).Select(_ =>
        {
            var chars = RandomNumberGenerator.GetItems<char>(Alphabet, 8);
            return $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}";
        }).ToList();

    /// <summary>Case, spaces and the dash do not matter when a code is typed back.</summary>
    public static byte[] Hash(string code) =>
        TokenHash.Of(new string(code.Where(char.IsAsciiLetterOrDigit).ToArray()).ToLowerInvariant());

    public static bool LooksLikeRecoveryCode(string? code) =>
        code is not null && code.Count(char.IsAsciiLetterOrDigit) == 8 && code.Any(char.IsAsciiLetter);
}

using System.Security.Cryptography;
using System.Text;

namespace SmartProcure.Shared.Extensions
{
    /// <summary>Time-based one-time passwords (RFC 6238, SHA-1, 6 digits, 30 seconds), compatible with authenticator apps.</summary>
    public static class TotpHelper
    {
        private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        private const int StepSeconds = 30;

        public static string GenerateSecret()
        {
            var bytes = RandomNumberGenerator.GetBytes(20);
            var builder = new StringBuilder();
            int buffer = 0, bitsLeft = 0;

            foreach (var b in bytes)
            {
                buffer = (buffer << 8) | b;
                bitsLeft += 8;
                while (bitsLeft >= 5)
                {
                    builder.Append(Base32Alphabet[(buffer >> (bitsLeft - 5)) & 31]);
                    bitsLeft -= 5;
                }
            }
            if (bitsLeft > 0)
                builder.Append(Base32Alphabet[(buffer << (5 - bitsLeft)) & 31]);

            return builder.ToString();
        }

        public static string BuildOtpAuthUri(string issuer, string account, string secret)
            => $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period={StepSeconds}";

        /// <summary>Returns the matched time step (to block replays), or null when the code is wrong. Accepts one step of clock drift.</summary>
        public static long? Verify(string secret, string code, long? lastUsedStep)
        {
            code = (code ?? string.Empty).Replace(" ", string.Empty);
            if (code.Length != 6 || !code.All(char.IsDigit))
                return null;

            var key = FromBase32(secret);
            var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / StepSeconds;

            for (var offset = -1; offset <= 1; offset++)
            {
                var step = currentStep + offset;
                if (lastUsedStep.HasValue && step <= lastUsedStep.Value)
                    continue;

                if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Compute(key, step)), Encoding.ASCII.GetBytes(code)))
                    return step;
            }
            return null;
        }

        private static string Compute(byte[] key, long step)
        {
            var counter = BitConverter.GetBytes(step);
            if (BitConverter.IsLittleEndian)
                Array.Reverse(counter);

            using var hmac = new HMACSHA1(key);
            var hash = hmac.ComputeHash(counter);
            var offset = hash[^1] & 0x0F;
            var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
            return (binary % 1_000_000).ToString("D6");
        }

        private static byte[] FromBase32(string input)
        {
            input = input.TrimEnd('=').ToUpperInvariant();
            var output = new List<byte>();
            int buffer = 0, bitsLeft = 0;

            foreach (var c in input)
            {
                var value = Base32Alphabet.IndexOf(c);
                if (value < 0)
                    continue;
                buffer = (buffer << 5) | value;
                bitsLeft += 5;
                if (bitsLeft >= 8)
                {
                    output.Add((byte)((buffer >> (bitsLeft - 8)) & 0xFF));
                    bitsLeft -= 8;
                }
            }
            return output.ToArray();
        }
    }
}

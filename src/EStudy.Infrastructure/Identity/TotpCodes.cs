using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace EStudy.Infrastructure.Identity;

// RFC 6238 / RFC 4226 with platform HMAC. No custom encryption or password hashing.
internal static class TotpCodes
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    internal static string EncodeBase32(ReadOnlySpan<byte> bytes)
    {
        var output = new StringBuilder((bytes.Length * 8 + 4) / 5);
        int bits = 0,
            buffer = 0;
        foreach (var value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                output.Append(Alphabet[(buffer >> bits) & 31]);
            }
        }
        if (bits > 0)
            output.Append(Alphabet[(buffer << (5 - bits)) & 31]);
        return output.ToString();
    }

    internal static string AtStep(ReadOnlySpan<byte> secret, long step)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        var digest = HMACSHA1.HashData(secret, counter);
        var offset = digest[^1] & 15;
        var number =
            BinaryPrimitives.ReadUInt32BigEndian(digest.AsSpan(offset, 4))
            & 0x7fffffff;
        return (number % 1_000_000).ToString(
            "D6",
            CultureInfo.InvariantCulture
        );
    }

    internal static long? Match(
        ReadOnlySpan<byte> secret,
        string? code,
        DateTimeOffset now,
        long lastAccepted
    )
    {
        if (code is not { Length: 6 } || code.Any(c => c is < '0' or > '9'))
            return null;
        var supplied = Encoding.ASCII.GetBytes(code);
        var step = now.ToUnixTimeSeconds() / 30;
        long? match = null;
        // Check all accepted steps; never accept a previously consumed or older step.
        for (var candidate = step - 1; candidate <= step + 1; candidate++)
            if (
                CryptographicOperations.FixedTimeEquals(
                    supplied,
                    Encoding.ASCII.GetBytes(AtStep(secret, candidate))
                )
                && candidate > lastAccepted
            )
                match = candidate;
        return match;
    }

    internal static string RecoveryHash(string code) =>
        Convert.ToHexString(
            SHA256.HashData(Encoding.ASCII.GetBytes(code.ToUpperInvariant()))
        );
}

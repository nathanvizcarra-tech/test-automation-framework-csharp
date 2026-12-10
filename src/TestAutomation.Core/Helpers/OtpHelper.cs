using System.Buffers.Binary;
using System.Security.Cryptography;

namespace TestAutomation.Core.Helpers;

/// <summary>Time-based one-time passwords (RFC 6238), as shown by authenticator apps.</summary>
public static class OtpHelper
{
    private const int TimeStepSeconds = 30;
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static string GenerateTotp(string base32Secret) => GenerateTotp(base32Secret, DateTimeOffset.UtcNow);

    public static string GenerateTotp(string base32Secret, DateTimeOffset time)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, time.ToUnixTimeSeconds() / TimeStepSeconds);
        byte[] hash = HMACSHA1.HashData(DecodeBase32(base32Secret), counter);
        int offset = hash[^1] & 0x0F;
        int code = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset)) & int.MaxValue;
        return (code % 1_000_000).ToString("D6");
    }

    private static byte[] DecodeBase32(string text)
    {
        var bytes = new List<byte>();
        int buffer = 0, bits = 0;
        foreach (char c in text.ToUpperInvariant().Where(c => c is not ('=' or ' ' or '-')))
        {
            int value = Base32Alphabet.IndexOf(c);
            if (value < 0)
            {
                throw new FormatException("The secret is not valid Base32");
            }
            buffer = ((buffer << 5) | value) & 0xFFF;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
            }
        }
        return [.. bytes];
    }
}

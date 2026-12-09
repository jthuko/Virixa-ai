using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Virixa.Api.Usage;

public static class SignedLeadIntake
{
    public static bool ValidHeaders(string eventId, string timestamp, string signature, DateTimeOffset now) =>
        eventId.Length is >= 1 and <= 96 && eventId.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_')
        && timestamp.Length <= 12 && long.TryParse(timestamp, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
        && seconds >= now.ToUnixTimeSeconds() - 300 && seconds <= now.ToUnixTimeSeconds() + 300
        && signature.Length == 64 && signature.All(Uri.IsHexDigit);

    public static bool Verify(string secret, Guid organizationId, Guid workflowId, string source,
        string eventId, string timestamp, string signature, byte[] body)
    {
        if (secret.Length != 44 || signature.Length != 64 || !signature.All(Uri.IsHexDigit)) return false;
        Span<byte> key = stackalloc byte[32];
        if (!Convert.TryFromBase64String(secret, key, out var size) || size != key.Length) return false;

        try
        {
            var digest = Convert.ToHexString(SHA256.HashData(body));
            var canonical = FormattableString.Invariant($"{organizationId:N}\n{workflowId:N}\n{source}\n{timestamp}\n{eventId}\n{digest}");
            var expected = HMACSHA256.HashData(key, Encoding.ASCII.GetBytes(canonical));
            return CryptographicOperations.FixedTimeEquals(expected, Convert.FromHexString(signature));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }
}

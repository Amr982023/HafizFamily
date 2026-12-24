using System.Security.Cryptography;
using Dafter.Application.Abstractions;

namespace Dafter.Infrastructure.Security;

/// <summary>Six digits from a cryptographic RNG, stored only as a hash and compared in constant time.</summary>
public sealed class OtpService : IOtpService
{
    public (string Code, string Hash) Generate()
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        return (code, Hash(code));
    }

    public string Hash(string code)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(code);
        return Convert.ToBase64String(SHA256.HashData(bytes));
    }

    public bool Matches(string code, string hash)
    {
        if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(hash)) return false;
        byte[] expected;
        try
        {
            expected = Convert.FromBase64String(hash);
        }
        catch (FormatException)
        {
            return false;
        }

        var actual = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(code));
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

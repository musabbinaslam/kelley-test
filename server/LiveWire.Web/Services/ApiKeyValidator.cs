using System.Security.Cryptography;
using System.Text;

namespace LiveWire.Web.Services;

public static class ApiKeyValidator
{
    public static bool IsValid(string? providedHeader, string configuredKey)
    {
        if (string.IsNullOrEmpty(configuredKey) || string.IsNullOrEmpty(providedHeader))
        {
            return false;
        }

        byte[] expected = Encoding.UTF8.GetBytes(configuredKey);
        byte[] actual = Encoding.UTF8.GetBytes(providedHeader);

        // FixedTimeEquals requires equal lengths; unequal length is an immediate reject
        // without leaking which bytes differed.
        if (expected.Length != actual.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }
}

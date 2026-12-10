using System.Security.Cryptography;

namespace Rym.Server.Features.Security.Services;

public static class SecurityPasswordGenerator
{
    public static string GenerateTemporaryPassword()
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
        Span<char> randomPart = stackalloc char[14];
        for (var i = 0; i < randomPart.Length; i++)
        {
            randomPart[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
        }

        return $"Rym!{new string(randomPart)}9aZ";
    }
}

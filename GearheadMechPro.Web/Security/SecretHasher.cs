// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Security.Cryptography;
using System.Text;

namespace GearheadMechPro.Web.Security;

/// <summary>Password hashes (PBKDF2) and API keys (random, stored as SHA-256).</summary>
public static class SecretHasher
{
    private const int SaltBytes = 16;
    private const int HashBytes = 32;
    private const int DefaultIterations = 210_000;
    private const string Prefix = "PBKDF2-SHA256";

    /// <summary>"PBKDF2-SHA256$iterations$salt$hash", salt and hash in Base64.</summary>
    public static string HashPassword(string password, int iterations = DefaultIterations)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        byte[] salt = RandomNumberGenerator.GetBytes(SaltBytes);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, HashBytes);
        return string.Join('$', Prefix, iterations.ToString(System.Globalization.CultureInfo.InvariantCulture),
                           Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    public static bool VerifyPassword(string password, string stored)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored)) return false;
        string[] parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != Prefix) return false;
        if (!int.TryParse(parts[1], out int iterations) || iterations < 10_000) return false;
        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>A new API key: 32 random bytes, Base64url, prefixed so it is recognized in a leak scan.</summary>
    public static string NewApiKey()
    {
        return "ghk_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
                               .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    public static string HashApiKey(string key)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();
    }

    public static bool VerifyApiKey(string key, string storedHash)
    {
        if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(storedHash)) return false;
        byte[] actual = Encoding.ASCII.GetBytes(HashApiKey(key));
        byte[] expected = Encoding.ASCII.GetBytes(storedHash.Trim().ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    /// <summary>A random token for a worker's automation endpoint.</summary>
    public static string NewWorkerToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }
}

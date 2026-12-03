using System.Security.Cryptography;
using System.Text;

namespace Ohrm.Core.Authentication;

/// <summary>
/// Password hashing compatible with OrangeHRM 5.x: bcrypt, cost 12 (PasswordHash::COST). Accounts created by 3.x still hold
/// a plain MD5 hex digest; those are verified once and must then be re-hashed by the caller.
/// <para>
/// Differs from the PHP original on purpose: the legacy MD5 digest is compared in constant time and exactly (PHP used a loose
/// <c>==</c>, which equates different "0e..." digests), and verification never throws on a malformed stored hash.
/// </para>
/// </summary>
public sealed class PasswordHasher
{
    public const int Cost = 12;

    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, Cost);
    }

    /// <summary>True for stored hashes produced by bcrypt ($2a$, $2b$, $2x$, $2y$). PHP's password_hash emits $2y$.</summary>
    public bool IsBcrypt(string storedHash)
    {
        return storedHash.Length >= 4 && storedHash[0] == '$' && storedHash[1] == '2' && storedHash[3] == '$';
    }

    /// <summary>True for a 3.x style MD5 hex digest (32 hex characters).</summary>
    public bool IsLegacyMd5(string storedHash)
    {
        if (storedHash.Length != 32)
        {
            return false;
        }
        foreach (var c in storedHash)
        {
            var isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
            if (!isHex)
            {
                return false;
            }
        }
        return true;
    }

    public bool Verify(string password, string storedHash)
    {
        try
        {
            // $2y$ (PHP) and $2a$/$2b$ are the same algorithm for UTF-8 input; normalising avoids depending on library support for $2y$.
            var normalized = storedHash.StartsWith("$2y$", StringComparison.Ordinal) ? "$2a$" + storedHash.Substring(4) : storedHash;
            return BCrypt.Net.BCrypt.Verify(password, normalized);
        }
        catch (Exception)
        {
            // A malformed stored hash must fail verification, never crash the login request.
            return false;
        }
    }

    public bool VerifyLegacyMd5(string password, string storedHash)
    {
        var digest = MD5.HashData(Encoding.UTF8.GetBytes(password));
        var computed = Convert.ToHexString(digest).ToLowerInvariant();
        var expected = storedHash.ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(computed), Encoding.ASCII.GetBytes(expected));
    }
}

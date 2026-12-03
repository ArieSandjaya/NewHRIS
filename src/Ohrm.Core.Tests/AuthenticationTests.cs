using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Ohrm.Core.Authentication;
using Xunit;

namespace Ohrm.Core.Tests;

public class PasswordHasherTests
{
    private static readonly PasswordHasher Hasher = new PasswordHasher();

    private static string Md5(string value) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    [Fact]
    public void Hash_then_verify_roundtrips_and_uses_cost_12()
    {
        var hash = Hasher.Hash("Correct-Horse-9");
        Assert.True(Hasher.IsBcrypt(hash));
        Assert.StartsWith("$2", hash);
        Assert.Contains("$12$", hash);
        Assert.True(Hasher.Verify("Correct-Horse-9", hash));
        Assert.False(Hasher.Verify("correct-horse-9", hash));
    }

    [Fact]
    public void Two_hashes_of_the_same_password_differ()
    {
        Assert.NotEqual(Hasher.Hash("same-password-1A!"), Hasher.Hash("same-password-1A!"));
    }

    [Fact]
    public void Php_style_2y_hashes_verify()
    {
        // PHP's password_hash() writes $2y$; it is the same algorithm as $2a$/$2b$.
        var hash = Hasher.Hash("Secret-Passw0rd!");
        var asPhp = "$2y$" + hash.Substring(4);
        Assert.True(Hasher.IsBcrypt(asPhp));
        Assert.True(Hasher.Verify("Secret-Passw0rd!", asPhp));
        Assert.False(Hasher.Verify("Wrong-Passw0rd!", asPhp));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("$2y$12$tooshort")]
    [InlineData("$2y$")]
    public void Malformed_stored_hashes_fail_instead_of_throwing(string stored)
    {
        Assert.False(Hasher.Verify("anything", stored));
    }

    [Fact]
    public void Legacy_md5_is_detected_and_verified()
    {
        var stored = Md5("old-password");
        Assert.True(Hasher.IsLegacyMd5(stored));
        Assert.False(Hasher.IsBcrypt(stored));
        Assert.True(Hasher.VerifyLegacyMd5("old-password", stored));
        Assert.True(Hasher.VerifyLegacyMd5("old-password", stored.ToUpperInvariant()));
        Assert.False(Hasher.VerifyLegacyMd5("other-password", stored));
    }

    [Theory]
    [InlineData("0123456789abcdef0123456789abcde")]   // 31 chars
    [InlineData("0123456789abcdef0123456789abcdeg")]  // not hex
    [InlineData("")]
    public void Non_md5_strings_are_not_legacy_hashes(string stored)
    {
        Assert.False(Hasher.IsLegacyMd5(stored));
    }

    [Fact]
    public void Magic_zero_e_digests_do_not_match_each_other()
    {
        // PHP's loose `==` treats "0e<digits>" strings as the number 0, so these two different passwords would compare equal.
        // The comparison here is exact, which fixes that weakness of the original.
        var a = Md5("240610708");
        var b = Md5("QNKCDZO");
        Assert.Matches("^0e[0-9]+$", a);   // precondition: both are well-known PHP "magic hash" inputs
        Assert.Matches("^0e[0-9]+$", b);
        Assert.NotEqual(a, b);
        Assert.False(Hasher.VerifyLegacyMd5("QNKCDZO", a));
        Assert.True(Hasher.VerifyLegacyMd5("240610708", a));
    }
}

public class PasswordPolicyTests
{
    private static readonly PasswordPolicy Policy = new PasswordPolicy();

    [Fact]
    public void A_strong_password_passes()
    {
        Assert.Empty(Policy.Validate("Str0ng!Passw0rd"));
    }

    [Theory]
    [InlineData("Sh0rt!a")]                // too short
    [InlineData("alllowercase1!")]         // no upper-case
    [InlineData("ALLUPPERCASE1!")]         // no lower-case
    [InlineData("NoDigitsHere!!")]         // no digit
    [InlineData("NoSpecial1234Ab")]        // no special character
    [InlineData("Has Space1!Abcd")]        // spaces are not allowed by default
    public void Weak_passwords_are_rejected(string password)
    {
        Assert.NotEmpty(Policy.Validate(password));
    }

    [Fact]
    public void Overlong_passwords_are_rejected()
    {
        Assert.NotEmpty(Policy.Validate(new string('a', 40) + "A1!" + new string('b', 40)));
    }

    [Fact]
    public void Errors_name_what_is_missing()
    {
        var errors = Policy.Validate("abc");
        Assert.Contains(errors, e => Regex.IsMatch(e, "at least 8"));
        Assert.Contains(errors, e => e.Contains("upper-case"));
    }
}

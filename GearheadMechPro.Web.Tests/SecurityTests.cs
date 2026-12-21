// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)

using GearheadMechPro.Web.Security;
using Xunit;

namespace GearheadMechPro.Web.Tests;

public class SecretHasherTests
{
    [Fact]
    public void A_password_verifies_against_its_own_hash_only()
    {
        string hash = SecretHasher.HashPassword("correct horse", iterations: 20_000);
        Assert.StartsWith("PBKDF2-SHA256$20000$", hash);
        Assert.True(SecretHasher.VerifyPassword("correct horse", hash));
        Assert.False(SecretHasher.VerifyPassword("correct horsE", hash));
        Assert.False(SecretHasher.VerifyPassword("", hash));
    }

    [Fact]
    public void Two_hashes_of_one_password_differ_by_their_salt()
    {
        Assert.NotEqual(SecretHasher.HashPassword("x", 20_000), SecretHasher.HashPassword("x", 20_000));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain")]
    [InlineData("PBKDF2-SHA256$100$AAAA$AAAA")]          // too few iterations to be accepted
    [InlineData("PBKDF2-SHA256$210000$not-base64$AAAA")]
    [InlineData("SHA1$210000$AAAA$AAAA")]
    public void A_malformed_hash_never_verifies(string stored)
    {
        Assert.False(SecretHasher.VerifyPassword("anything", stored));
    }

    [Fact]
    public void An_api_key_verifies_against_its_hash_in_either_case()
    {
        string key = SecretHasher.NewApiKey();
        Assert.StartsWith("ghk_", key);
        string hash = SecretHasher.HashApiKey(key);
        Assert.Equal(64, hash.Length);
        Assert.True(SecretHasher.VerifyApiKey(key, hash));
        Assert.True(SecretHasher.VerifyApiKey(key, hash.ToUpperInvariant()));
        Assert.False(SecretHasher.VerifyApiKey(key + "x", hash));
        Assert.False(SecretHasher.VerifyApiKey(key, ""));
    }
}

public class UserIdentityTests
{
    [Theory]
    [InlineData(@"CONTOSO\jane.doe")]
    [InlineData("jane@contoso.com")]
    [InlineData("../../etc")]
    [InlineData("CON")]
    [InlineData("名前")]
    public void A_folder_name_is_safe_for_any_user_name(string userName)
    {
        string folder = UserIdentity.ToFolderName(userName);
        Assert.DoesNotContain("..", folder);
        Assert.Equal(-1, folder.IndexOfAny(Path.GetInvalidFileNameChars()));
        Assert.Matches("^[a-z0-9_-]+-[0-9a-f]{8}$", folder);
    }

    [Fact]
    public void Names_that_map_to_the_same_letters_get_different_folders()
    {
        Assert.NotEqual(UserIdentity.ToFolderName("a@b"), UserIdentity.ToFolderName("a_b"));
        Assert.Equal(UserIdentity.ToFolderName("Jane"), UserIdentity.ToFolderName("jane"));
    }
}

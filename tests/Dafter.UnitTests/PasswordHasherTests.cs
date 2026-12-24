using Dafter.Infrastructure.Security;

namespace Dafter.UnitTests;

public sealed class PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_does_not_contain_the_password()
    {
        var hash = _hasher.Hash("correct horse battery staple");
        Assert.DoesNotContain("correct horse battery staple", hash);
        Assert.StartsWith("pbkdf2-sha256$210000$", hash);
    }

    [Fact]
    public void Verify_accepts_the_right_password_and_rejects_the_wrong_one()
    {
        var hash = _hasher.Hash("Str0ngPass!");
        Assert.True(_hasher.Verify("Str0ngPass!", hash));
        Assert.False(_hasher.Verify("Str0ngPass", hash));
        Assert.False(_hasher.Verify("", hash));
    }

    [Fact]
    public void Two_hashes_of_the_same_password_differ()
    {
        Assert.NotEqual(_hasher.Hash("same-password"), _hasher.Hash("same-password"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("pbkdf2-sha256$210000$!!!$???")]
    [InlineData("bcrypt$10$abc$def")]
    public void Verify_returns_false_for_a_malformed_hash(string hash)
    {
        Assert.False(_hasher.Verify("whatever", hash));
    }
}

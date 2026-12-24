using Dafter.Infrastructure.Security;

namespace Dafter.UnitTests;

public sealed class OtpServiceTests
{
    private readonly OtpService _otp = new();

    [Fact]
    public void Generated_code_is_six_digits_and_hashed_separately()
    {
        var (code, hash) = _otp.Generate();
        Assert.Equal(6, code.Length);
        Assert.True(int.TryParse(code, out _));
        Assert.NotEqual(code, hash);
        Assert.True(_otp.Matches(code, hash));
    }

    [Fact]
    public void Wrong_code_does_not_match()
    {
        var (code, hash) = _otp.Generate();
        var wrong = code == "000000" ? "111111" : "000000";
        Assert.False(_otp.Matches(wrong, hash));
    }
}

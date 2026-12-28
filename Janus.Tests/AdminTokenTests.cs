public class AdminTokenTests
{
    [Fact]
    public void VerifyAdminToken_ReturnsTrue_OnMatchingHash()
    {
        var token = Tokens.Generate();
        var hashedToken = Tokens.Hash(token);

        bool result = AdminToken.VerifyAdminToken(token, hashedToken);
        Assert.True(result);
    }

    [Fact]
    public void VerifyAdminToken_ReturnsFalse_OnDifferentHash()
    {
        var token1 = Tokens.Generate();
        var token2 = Tokens.Generate();

        var token2Hashed = Tokens.Hash(token2);

        bool result = AdminToken.VerifyAdminToken(token1, token2Hashed);
        Assert.False(result);
    }
}
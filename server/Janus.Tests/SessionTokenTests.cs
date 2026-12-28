public class SessionTokenTests
{
    [Fact]
    public void HashIfValid_ReturnsNull_WhenTokenIsNull()
    {
        var result = SessionToken.HashIfValid(null);

        Assert.Null(result);
    }

    [Fact]
    public void HashIfValid_ReturnsNull_WhenTokenIsWhitespaceOnly()
    {
        var result = SessionToken.HashIfValid("   ");

        Assert.Null(result);
    }

    [Fact]
    public void HashIfValid_ReturnsNull_WhenTokenIsLessThan32Characters()
    {
        var result = SessionToken.HashIfValid("123456789"); // Less than 32 characters.

        Assert.Null(result);
    }

    [Fact]
    public void HashIfValid_ReturnsNotNull_WhenTokenIsGreaterOrEqualTo32Characters()
    {
        var token = "123456789asdfghjklzxcvbnmqwertyuiop"; // At least 32 characters or greater.
        var result = SessionToken.HashIfValid(token);

        Assert.NotNull(result);
    }

    [Fact]
    public void HashIfValid_ReturnsSameHashTwice_WhenTheSameTokenIsHashed()
    {
        var token = "123456789asdfghjklzxcvbnmqwertyuiop";
        var result1 = SessionToken.HashIfValid(token);
        var result2 = SessionToken.HashIfValid(token);

        Assert.Equal(result1, result2);
    }

    [Fact]
    public void HashIfValid_ReturnsTrimmedToken_WhenTokenHasOuterWhitespace()
    {
        var token = "   123456789asdfghjklzxcvbnmqwertyuiop   ";
        var trimmedToken = "123456789asdfghjklzxcvbnmqwertyuiop";

        var result1 = SessionToken.HashIfValid(token);
        var result2 = SessionToken.HashIfValid(trimmedToken);

        Assert.Equal(result1, result2); // Both should be trimmed at this point.
    }
}
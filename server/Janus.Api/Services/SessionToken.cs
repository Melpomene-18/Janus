public static class SessionToken
{
    const string XSessionToken = "X-Session-Token";
    const int MinTokenLength = 32;
    public static string? ReadSessionTokenHeader(HttpRequest request)
    {
        // Parse a string contained in X-Session-Token, ensures its not empty, before returning it's raw value if successful.
        string? raw = request.Headers[XSessionToken];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        return raw;
    }

    public static string? HashIfValid(string? raw)
    {
        // For all intents and purposes it is redundant, but allows it to be tested independently.
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        // We want to make sure that the token has no whitespace before we check the length, since it could cause the token to go through.
        raw = raw.Trim();

        // Session tokens should always be a minimum length (32 characters as of now), thus we validate.
        if (raw.Length < MinTokenLength)
        {
            return null;
        }
        return Tokens.Hash(raw);
    }
}
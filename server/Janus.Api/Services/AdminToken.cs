using System.Security.Cryptography;
using System.Text;
using Janus.Api.Data;
using Microsoft.EntityFrameworkCore;

public static class AdminToken
{
    const string XAdminToken = "X-Admin-Token";
    public static string? ReadAdminTokenHeader(HttpRequest request)
    {
        string? raw = request.Headers[XAdminToken];
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }
        return raw;
    }

    public static bool VerifyAdminToken(string raw, string storedAdminTokenHash)
    {
        raw = raw.Trim();
        string token = Tokens.Hash(raw);

        // To Compare our admin token hashes, we need to convert them to UTF8 byte arrays
        // Before actually comparing.
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(token),
            Encoding.UTF8.GetBytes(storedAdminTokenHash)
        );
    }

    public static async Task<IResult?> CheckAdminAsync(Guid id, HttpRequest request, AppDb db)
    {
        // We need an admin token to actually work with.
        string? rawToken = ReadAdminTokenHeader(request);
        if (rawToken is null)
        {
            return Results.Problem(detail: "Invalid admin token.", statusCode: StatusCodes.Status401Unauthorized);
        }

        // We want to ensure that the provided id corresponds to a preexisting event.
        var adminTokenHash = await db.Events
            .Where(r => r.Id == id)
            .Select(r => r.AdminTokenHash)
            .FirstOrDefaultAsync();

        if (adminTokenHash is null)
        {
            return Results.Problem(detail: "Event not found.", statusCode: StatusCodes.Status404NotFound);
        }

        // We want to make sure that the provided admin token also matches with the provided session's admin hash.
        bool hasMatch = VerifyAdminToken(rawToken, adminTokenHash);
        if (!hasMatch)
        {
            return Results.Problem(detail: "Forbidden.", statusCode: StatusCodes.Status403Forbidden);
        }

        return null; // Token is valid for this event.
    }
}
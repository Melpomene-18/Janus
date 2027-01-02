using Janus.Api.Data;
using Janus.Api.Dtos;
using Janus.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api.Endpoints;

public static class RsvpEndpoints
{
    public static void MapRsvpEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/events/{id}/rsvp", async (Guid id, HttpRequest request, RsvpRequest rsvp, AppDb db) =>
        {  
            // First, we need to ensure that we have a valid session token. Hashes if so.
            string? tokenHash = SessionToken.HashIfValid(SessionToken.ReadSessionTokenHeader(request));
            if (tokenHash is null)
            {
                return Results.Problem(detail: "Missing or invalid session token.", statusCode: StatusCodes.Status401Unauthorized);
            }

            // Open a transaction.
            await using var transaction = await db.Database.BeginTransactionAsync();

            // Attempts to find the event using the provided id. Returns a 404 if not found.
            var rsvpEvent = await db.Events
                .FromSql($"SELECT * FROM \"Events\" WHERE \"Id\" = {id} FOR UPDATE") // We want to lock the specific event row.
                .FirstOrDefaultAsync();

            if (rsvpEvent is null)
            {
                return Results.Problem(detail: "Event not found.", statusCode: StatusCodes.Status404NotFound);
            }

            // Obtain the number of active rsvp's to that event.
            int rsvpGoing = await db.Rsvps.CountAsync((r) => r.EventId == id && r.Status == RsvpStatus.Going);

            // Checks to ensure that the user hasn't already submitted an rsvp (or at least, one that isn't already cancelled).
            var rsvpExist = await db.Rsvps.FirstOrDefaultAsync(r => r.EventId == id && r.SessionTokenHash == tokenHash);
            if (rsvpExist is not null && rsvpExist.Status != RsvpStatus.Cancelled)
            {
                return Results.Problem(detail: "Duplicate rsvp found.", statusCode: StatusCodes.Status409Conflict);
            }
            
            Rsvp rsvpRecord;
            if (rsvpExist is not null && rsvpExist.Status == RsvpStatus.Cancelled)
            {
                rsvpExist.DisplayName = rsvp.DisplayName;
                rsvpExist.Email = rsvp.Email;
                rsvpExist.CreatedAt = DateTime.UtcNow;
                rsvpExist.Status = rsvpGoing >= rsvpEvent.Capacity ? RsvpStatus.Waitlisted : RsvpStatus.Going;
                rsvpExist.CheckedInAt = null;
                rsvpRecord = rsvpExist;
            } else
            {
                // Add the rsvp to our rsvp table,
                rsvpRecord = new Rsvp
                {
                    EventId = id,
                    SessionTokenHash = tokenHash,
                    DisplayName = rsvp.DisplayName,
                    Email = rsvp.Email,
                    Status = rsvpGoing >= rsvpEvent.Capacity ? RsvpStatus.Waitlisted : RsvpStatus.Going
                };
                db.Rsvps.Add(rsvpRecord);
            }

            // Save changes and commit the transaction.
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            // Return a 201 status.
            return Results.Created($"/me/rsvps", new { rsvpRecord.Id, rsvpRecord.Status, rsvpRecord.EventId });
        })
        .RequireRateLimiting("general");

        app.MapGet("/me/rsvps", async (HttpRequest request, AppDb db) =>
        {
            // Get the token hash, ensure it's valid.
            string? tokenHash = SessionToken.HashIfValid(SessionToken.ReadSessionTokenHeader(request));
            if (tokenHash is null)
            {
                return Results.Problem(detail: "Missing or invalid session token.", statusCode: StatusCodes.Status401Unauthorized);
            }

            // Gather from the database information about the RSVPs that the user currently has, excluding Cancelled ones.
            var myEvents = await db.Rsvps
                .Where((r) => r.SessionTokenHash == tokenHash && r.Status != RsvpStatus.Cancelled)
                .OrderBy(r => r.Event.StartsAt)
                .Select((r) => new
                {
                    r.Status,
                    Event = new 
                    {
                    r.Event.Id,
                    r.Event.Title,
                    r.Event.Location,
                    r.Event.StartsAt
                    }
                })
                .ToListAsync();

            // Return those RSVPs.
            return Results.Ok(myEvents);
        })
        .RequireRateLimiting("general");
        
        app.MapDelete("/events/{id}/rsvp", async (Guid id, HttpRequest request, AppDb db) =>
        {
            // Hashes and validates the session token.
            string? tokenHash = SessionToken.HashIfValid(SessionToken.ReadSessionTokenHeader(request));
            if (tokenHash is null)
            {
                return Results.Problem(detail: "Missing or invalid session token.", statusCode: StatusCodes.Status401Unauthorized);
            }

            // Creates a transaction.
            await using var transaction = await db.Database.BeginTransactionAsync();

            // Checks to see if the event exists before locking it.
            var rsvpEvent = await db.Events
                .FromSql($"SELECT * FROM \"Events\" WHERE \"Id\" = {id} FOR UPDATE") // We want to lock the specific event row.
                .FirstOrDefaultAsync();

            if (rsvpEvent is null)
            {
                return Results.Problem(detail: "Event not found.", statusCode: StatusCodes.Status404NotFound);
            }

            // Checks to see if the user already submitted an rsvp, and that it isn't already cancelled.
            var rsvp = await db.Rsvps.FirstOrDefaultAsync(r => 
                r.EventId == id 
                && r.SessionTokenHash == tokenHash 
                && r.Status != RsvpStatus.Cancelled
            );

            if (rsvp is null)
            {
                return Results.Problem(detail: "Either the user has not rsvp'd, or the rsvp was cancelled.", statusCode: StatusCodes.Status404NotFound);
            }

            bool wasGoing = rsvp.Status == RsvpStatus.Going;
            rsvp.Status = RsvpStatus.Cancelled;

            if (wasGoing)
            {
                // Determines the person next in line to be promoted in the rsvp list.
                var nextInLine = await db.Rsvps
                    .Where(r => r.EventId == id && r.Status == RsvpStatus.Waitlisted)
                    .OrderBy(r => r.CreatedAt)
                    .ThenBy(r => r.Id) // Easy way to deal with tie breakers.
                    .FirstOrDefaultAsync();
                
                if (nextInLine is not null)
                {
                    nextInLine.Status = RsvpStatus.Going;
                }
            }

            // Save and commit changes.
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return Results.NoContent();        
        })
        .RequireRateLimiting("general");
    }
}
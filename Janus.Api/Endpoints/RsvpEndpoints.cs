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
            // TODO: Adding this here now, but later on I will need to readjust logic so that we can re-RSVP to events the user cancelled from.
            // TODO: Also adding this, but plan on solving next. Currently there is a race condition between submitting two request tokens from the same user at the same time.
            // TODO: Lastly, a race condition from two different users at the same time right before max capacity. Can result in the capacity exceeding the limit.

            // First, we need to ensure that we have a valid session token. Hashes if so.
            string? tokenHash = SessionToken.HashIfValid(SessionToken.ReadHeader(request));
            if (tokenHash is null)
            {
                return Results.Unauthorized();
            }

            // Attempts to find the event using the provided id. Returns a 404 if not found.
            Event? rsvpEvent = await db.Events.FindAsync(id);
            if (rsvpEvent is null)
            {
                return Results.NotFound("Event not found.");
            }

            // Checks to ensure that the user hasn't already submitted an rsvp.
            bool hasRsvp = await db.Rsvps.AnyAsync(r => r.EventId == id && r.SessionTokenHash == tokenHash);
            if (hasRsvp)
            {
                return Results.Conflict("Duplicate rsvp found.");
            }

            // Obtain the number of active rsvp's to that event, creating a new Rsvp object in accordance to it.
            int rsvpGoing = await db.Rsvps.CountAsync((r) => r.EventId == id && r.Status == RsvpStatus.Going);
            Rsvp newRsvp = new()
            {
                EventId = id,
                SessionTokenHash = tokenHash,
                DisplayName = rsvp.DisplayName,
                Email = rsvp.Email,
                Status = rsvpGoing >= rsvpEvent.Capacity ? RsvpStatus.Waitlisted : RsvpStatus.Going
            };

            // Add the rsvp to our rsvp table, before saving the changes.
            db.Rsvps.Add(newRsvp);
            await db.SaveChangesAsync();

            // Return a 201 status.
            return Results.Created($"/me/rsvps", new { newRsvp.Id, newRsvp.Status, newRsvp.EventId });
        });

        app.MapGet("/me/rsvps", async (HttpRequest request, AppDb db) =>
        {
            // Get the token hash, ensure it's valid.
            string? tokenHash = SessionToken.HashIfValid(SessionToken.ReadHeader(request));
            if (tokenHash is null)
            {
                return Results.Unauthorized();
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
        });
    }
}
// TODO: Validate and enforce DateTimes to contain a mandatory Z. 

using Janus.Api.Data;
using Janus.Api.Dtos;
using Janus.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Janus.Api.Endpoints;

public static class EventEndpoints
{
    public static void MapEventEndpoints(this IEndpointRouteBuilder app)
    {
        var events = app.MapGroup("/events");

        events.MapPost("/", async (CreateEventRequest req, AppDb db) =>
        {
            // Grab the UtcDateTime, which, as a DateTimeOffset should now have it's offset applied.
            var startsAtUtc = req.StartsAt.UtcDateTime;

            // Ensures the user isn't creating an event scheduled in the past. Has a 1 minute grace period.
            if (startsAtUtc < DateTime.UtcNow.AddMinutes(-1))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    { nameof(req.StartsAt), ["Start time cannot be in the past."] }
                });
            }

            // Generate an admin token using our token helper.
            string adminToken = Tokens.Generate();

            // Creates a new Event object. Id, and CreatedAt are filled with their default values.
            Event newEvent = new()
            {
                Title = req.Title,
                Description = req.Description,
                Location = req.Location,
                StartsAt = startsAtUtc,
                Capacity = req.Capacity,
                AdminTokenHash = Tokens.Hash(adminToken), // Hashes the admin token.
            };

            // Add, before committing the Event to the database.
            db.Events.Add(newEvent);
            await db.SaveChangesAsync();
            
            // Return the link, as well as the admin token.
            return Results.Created($"/events/{newEvent.Id}", new { newEvent.Id, adminToken });
        })
        .RequireRateLimiting("create-event");

        events.MapGet("/{id}", async (Guid id, AppDb db) =>
        {
            // Attempts to find the requested event, and if null returns not found.
            Event? res = await db.Events.FindAsync(id);
            if (res is null)
            {
                return Results.Problem(detail: "Event not found.", statusCode: StatusCodes.Status404NotFound);
            }

            // Calculates the number of slots left available by first deducing how many people are going in the first place.
            int rsvpGoing = await db.Rsvps.CountAsync((r) => r.EventId == id && r.Status == RsvpStatus.Going);
            int numSlotsLeft = res.Capacity - rsvpGoing;

            // Constructs an anonymous object to represent the information provided by the id.
            var resEvent = new
            {
                res.Id,
                res.Title,
                res.Description,
                res.Location,
                res.StartsAt,
                res.Capacity,
                SpotsLeft = numSlotsLeft
            };

            // Return the anonymous object.
            return Results.Ok(resEvent);
        });
    }
}
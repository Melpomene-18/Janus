using Janus.Api.Data;
using Janus.Api.Models;
using Microsoft.EntityFrameworkCore;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup("/events/{id}");

        admin.MapGet("/manage", async (Guid id, HttpRequest request, AppDb db) =>
        {
            var denied = await AdminToken.CheckAdminAsync(id, request, db);
            if (denied is not null)
            {
                return denied;
            }

            // Technically combines information through a two pass as far as I'm aware.
            // TODO: Optimize.
            var eventData = await db.Events
                .Where(e => e.Id == id)
                .Select(e => new
                {
                    e.Id,
                    e.Title,
                    e.Description,
                    e.Location,
                    e.Capacity,
                    e.StartsAt,
                    Rsvps = e.Rsvps
                        .Where(r => r.Status != RsvpStatus.Cancelled)
                        .OrderBy(r => r.Status) // This technically works by coincidence, while it shouldn't be an issue, changes to statuses will throw off results.
                        .ThenBy(r => r.CreatedAt)
                        .Select(r => new
                        {
                            r.Id,
                            r.DisplayName,
                            r.Email,
                            r.Status,
                            r.CreatedAt,
                            r.CheckedInAt
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            return Results.Ok(eventData);
        });

        admin.MapPost("/checkin/{rsvpId}", async (Guid id, Guid rsvpId, HttpRequest request, AppDb db) =>
        {
            // TODO: Transaction lock. Technically you can check in at the same time someone cancels. Granted, the race condition is cosmetic, but worth noting.
            
            var denied = await AdminToken.CheckAdminAsync(id, request, db);
            if (denied is not null)
            {
                return denied;
            }

            var rsvpRow = await db.Rsvps
                .Where(r => r.EventId == id && r.Id == rsvpId)
                .FirstOrDefaultAsync();
            
            if (rsvpRow is null)
            {
                return Results.Problem(detail: "RSVP not found.", statusCode: StatusCodes.Status404NotFound);
            }

            if (rsvpRow.Status != RsvpStatus.Going)
            {
                return Results.Problem(detail: "Can't check in to an event you aren't already going to.", statusCode: StatusCodes.Status409Conflict);
            }

            if (rsvpRow.CheckedInAt is null)
            {
                rsvpRow.CheckedInAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }

            return Results.NoContent();
        });
    }
}
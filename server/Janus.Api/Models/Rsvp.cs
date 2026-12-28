using System.ComponentModel.DataAnnotations.Schema;

namespace Janus.Api.Models;

public class Rsvp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [ForeignKey("Event")] // Technically redundant, makes it more explicit for readers.
    public Guid EventId { get; set; }
    public Event Event { get; set; } = null!;
    public required string SessionTokenHash { get; set; }
    public required string DisplayName { get; set; }
    public string? Email { get; set; }
    public RsvpStatus Status { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CheckedInAt { get; set; }
}
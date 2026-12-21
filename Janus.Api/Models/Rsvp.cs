using System.ComponentModel.DataAnnotations.Schema;

namespace Janus.Api.Models;

public class Rsvp
{
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [ForeignKey("Event")]
    public required string EventId { get; set; }
    public required Event Event { get; set; }
    public required string SessionTokenHash { get; set; }
    public required string DisplayName { get; set; }
    public string? Email { get; set; }
    public RsvpStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CheckedInAt { get; set; }
}
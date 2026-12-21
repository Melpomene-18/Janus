namespace Janus.Api.Models;

public class Event
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public required string Title { get; set; }
    public string? Description { get; set; } 
    public required string Location { get; set; }
    public DateTime StartsAt { get; set; }
    public int Capacity { get; set; }
    public required string AdminTokenHash { get; set; }
    public DateTime CreatedAt {get; set; } = DateTime.UtcNow;
    public List<Rsvp> Rsvps { get; set; } = new();
}
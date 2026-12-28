using System.ComponentModel.DataAnnotations;

namespace Janus.Api.Dtos;

public record CreateEventRequest(
    [Required][StringLength(100)] string Title,
    [StringLength(1000)] string? Description,
    [Required][StringLength(100)] string Location,
    DateTimeOffset StartsAt,
    [Range(1, 500)] int Capacity
);
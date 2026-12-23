using System.ComponentModel.DataAnnotations;

namespace Janus.Api.Dtos;

public record RsvpRequest(
    [Required][StringLength(100)] string DisplayName,
    [EmailAddress][StringLength(254)] string? Email // Note: Must convert "" to null in React, otherwise it will fail.
);
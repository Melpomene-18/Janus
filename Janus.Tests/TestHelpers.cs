using System.Net;
using Janus.Api.Dtos;

public static class TestHelpers
{
    public static async Task<Guid> CreateEventAsync(HttpClient client, int capacity)
    {
        CreateEventRequest payload = new(
            Title: "This is an event",
            Description: "Hello World",
            Location: "Here",
            StartsAt: DateTimeOffset.UtcNow.AddDays(1),
            Capacity: capacity
        );
        var response = await client.PostAsJsonAsync("/events", payload);
        response.EnsureSuccessStatusCode(); // In case creation ever fails.

        var created = await response.Content.ReadFromJsonAsync<CreatedEvent>();
        return created!.Id;
    }

    public static async Task<HttpResponseMessage> RsvpAsync(HttpClient client, Guid eventId, string token)
    {
        HttpRequestMessage request = new(HttpMethod.Post, $"/events/{eventId}/rsvp");
        request.Headers.Add("X-Session-Token", token);
        request.Content = JsonContent.Create(new RsvpRequest 
        (
            DisplayName: "Hello", 
            Email:  "email@email.com" 
        ));

        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> CancelAsync(HttpClient client, Guid eventId, string token)
    {
        HttpRequestMessage request = new(HttpMethod.Delete, $"/events/{eventId}/rsvp");
        request.Headers.Add("X-Session-Token", token);
        return await client.SendAsync(request);
    }

    public static async Task<List<MyRsvp>> GetMyRsvpsAsync(HttpClient client, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/me/rsvps");
        request.Headers.Add("X-Session-Token", token);

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<MyRsvp>>() ?? [];
    }

    // Repetitive logic, put it here to ease redundancy for RSVP tests that require a returned status.
    public static async Task<string> RsvpStatusAsync(HttpClient client, Guid eventId, string token)
    {
        var response = await RsvpAsync(client, eventId, token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RsvpResult>();
        return body!.Status;
    }
}

public record CreatedEvent(Guid Id, string AdminToken);
public record RsvpResult(Guid Id, string Status, Guid EventId);
public record MyRsvp(string Status, MyRsvpEvent Event);
public record MyRsvpEvent(Guid Id, string Title, string Location, DateTimeOffset StartsAt);
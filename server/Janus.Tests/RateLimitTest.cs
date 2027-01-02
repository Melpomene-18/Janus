using System.Net;
using Janus.Api.Dtos;

public class RateLimitTest
{
    [Fact]
    public async Task CreateEvent_ReturnsTooManyRequests_WhenRateLimitIsExceeded()
    {
        await using var factory = new JanusFactory().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:CreateEvent:PermitLimit", "2");
        });
        using var client = factory.CreateClient();

        await TestHelpers.CreateEventAsync(client, 5);
        await TestHelpers.CreateEventAsync(client, 5);
        CreateEventRequest payload = new(
            Title: "Third event",
            Description: null,
            Location: "Here",
            StartsAt: DateTimeOffset.UtcNow.AddDays(1),
            Capacity: 5
        );
        var response = await client.PostAsJsonAsync("/events", payload);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);

        // Reads the status body, since this is explicitly one that we defined in our Program.cs file.
        // Hence the need to assert it.
        var resBody = await response.Content.ReadAsStringAsync();
        Assert.Contains("Too many requests", resBody);
    }

    [Fact]
    public async Task PostRsvp_ReturnsTooManyRequests_WhenRateLimitIsExceeded()
    {
        await using var factory = new JanusFactory().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("RateLimiting:General:PermitLimit", "2");
        });
        using var client = factory.CreateClient();

        var id = await TestHelpers.CreateEventAsync(client, 5);
        string token1 = Guid.NewGuid().ToString("N");
        string token2 = Guid.NewGuid().ToString("N");
        string token3 = Guid.NewGuid().ToString("N");

        await TestHelpers.RsvpAsync(client, id, token1);
        await TestHelpers.RsvpAsync(client, id, token1);
        var response = await TestHelpers.RsvpAsync(client, id, token3);
        
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);

        // Reads the status body, since this is explicitly one that we defined in our Program.cs file.
        // Hence the need to assert it.
        var resBody = await response.Content.ReadAsStringAsync();
        Assert.Contains("Too many requests", resBody);
    }
}
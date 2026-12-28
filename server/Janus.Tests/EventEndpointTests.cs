using System.Net;
using Janus.Api.Dtos;
using Microsoft.VisualBasic;

public class EventEndpointTests : IClassFixture<JanusFactory>
{
    private readonly HttpClient _client;

    public EventEndpointTests(JanusFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetEvents_ReturnsNotFound_WhenEventDoesNotExist()
    {
        var response = await _client.GetAsync($"/events/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetEvents_Returns200_WhenEventDoesExist()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 20);
        var response = await  _client.GetAsync($"/events/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_ReturnsCreated()
    {
        CreateEventRequest payload = new(
            Title: "This is an event",
            Description: "Hello World",
            Location: "Here",
            StartsAt: DateTimeOffset.UtcNow.AddDays(1),
            Capacity: 30
        );
        var response = await _client.PostAsJsonAsync("/events", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("", 10, 1)]
    [InlineData("   ", 10, 1)]
    [InlineData("Title", 0, 1)]
    [InlineData("Title", 501, 1)]
    [InlineData("Title", 10, -1)]
    public async Task CreateEvent_ReturnsBadRequest_WhenInputIsInvalid(string title, int capacity, int daysFromNow)
    {
        CreateEventRequest payload = new(
            Title: title,
            Description: "Hello",
            Location: "Somewhere",
            StartsAt: DateTimeOffset.UtcNow.AddDays(daysFromNow),
            Capacity: capacity
        );
        var response = await _client.PostAsJsonAsync("/events", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
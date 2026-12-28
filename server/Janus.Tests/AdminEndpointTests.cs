using System.Net;

public class AdminEndpointTests: IClassFixture<JanusFactory>
{
    private readonly HttpClient _client;

    public AdminEndpointTests(JanusFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ManageEvent_ReturnsNotFound_OnUnknownEvent()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/events/{Guid.NewGuid()}/manage");
        request.Headers.Add("X-Admin-Token", Guid.NewGuid().ToString("N"));

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ManageEvent_ReturnsUnauthorized_GivenNoAdminTokenHeader()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, $"/events/{Guid.NewGuid()}/manage");
        // With no provided admin token, it should cause the request to provide a 401 Unauthorized status code.
        
        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ManageEvent_ReturnsForbidden_GivenIncorrectAdminToken()
    {
        // The admin token isn't needed, since we're testing an explicitly incorrect token.
        var id = await TestHelpers.CreateEventAsync(_client, 1);

        var request = new HttpRequestMessage(HttpMethod.Get, $"/events/{id}/manage");
        request.Headers.Add("X-Admin-Token", Guid.NewGuid().ToString("N")); // Should almost undoubtedly be incorrect.

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ManageEvent_ReturnsOk_GivenValidIdAndToken()
    {
        var eventObj = await TestHelpers.CreateEventWithTokenAsync(_client, 1);
        var id = eventObj.Id;
        var adminToken = eventObj.AdminToken;

        var request = new HttpRequestMessage(HttpMethod.Get, $"/events/{id}/manage");
        request.Headers.Add("X-Admin-Token", adminToken); 

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ManageEvent_ExcludesCancelledRsvps()
    {
        var eventObj = await TestHelpers.CreateEventWithTokenAsync(_client, 5);
        var id = eventObj.Id;
        var adminToken = eventObj.AdminToken;

        string token1 = Guid.NewGuid().ToString("N");
        string token2 = Guid.NewGuid().ToString("N");;

        await TestHelpers.RsvpStatusAsync(_client, id, token1);
        await TestHelpers.RsvpStatusAsync(_client, id, token2);

        var cancel = await TestHelpers.CancelAsync(_client, id, token2);
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        var manage = await TestHelpers.ManageAsync(_client, id, adminToken);

        // Only User 1's rsvps should be listed.
        var remaining = Assert.Single(manage.Rsvps);
        Assert.Equal("Going", remaining.Status);
    }

    [Fact]
    public async Task CheckIn_ReturnsNoContent_GivenGoingUserCheckIn()
    {
        var eventObj = await TestHelpers.CreateEventWithTokenAsync(_client, 1);
        var id = eventObj.Id;
        var adminToken = eventObj.AdminToken;
        
        Assert.Equal("Going", await TestHelpers.RsvpStatusAsync(_client, id, Guid.NewGuid().ToString("N")));

        // Before check-in: one RSVP, not checked in.
        var before = await TestHelpers.ManageAsync(_client, id, adminToken);
        var rsvp = Assert.Single(before.Rsvps);
        Assert.Null(rsvp.CheckedInAt);

        var checkIn = await TestHelpers.CheckInAsync(_client, id, rsvp.Id, adminToken);
        Assert.Equal(HttpStatusCode.NoContent, checkIn.StatusCode);

        // After check-in: the same RSVP now has a timestamp.
        var after = await TestHelpers.ManageAsync(_client, id, adminToken);
        Assert.NotNull(Assert.Single(after.Rsvps).CheckedInAt);
    }

    [Fact]
    public async Task CheckIn_ReturnsConflict_GivenWaitlistedUser()
    {
        var eventObj = await TestHelpers.CreateEventWithTokenAsync(_client, 1);
        var id = eventObj.Id;
        var adminToken = eventObj.AdminToken;

        Assert.Equal("Going", await TestHelpers.RsvpStatusAsync(_client, id, Guid.NewGuid().ToString("N")));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, Guid.NewGuid().ToString("N")));

        var manage = await TestHelpers.ManageAsync(_client, id, adminToken);
        var waitlisted = Assert.Single(manage.Rsvps, r => r.Status == "Waitlisted");

        var checkIn = await TestHelpers.CheckInAsync(_client, id, waitlisted.Id, adminToken);
        Assert.Equal(HttpStatusCode.Conflict, checkIn.StatusCode);
    }

    [Fact]
    public async Task CheckIn_ReturnsNotFound_GivenRsvpFromDifferentEvent()
    {
        var eventObj1 = await TestHelpers.CreateEventWithTokenAsync(_client, 5);
        var id1 = eventObj1.Id;
        var adminToken1 = eventObj1.AdminToken;

        var eventObj2 = await TestHelpers.CreateEventWithTokenAsync(_client, 5);
        var id2 = eventObj2.Id;
        var adminToken2 = eventObj2.AdminToken;

        // The RSVP belongs to event 2.
        await TestHelpers.RsvpStatusAsync(_client, id2, Guid.NewGuid().ToString("N"));
        var manage2 = await TestHelpers.ManageAsync(_client, id2, adminToken2);
        var rsvp2 = Assert.Single(manage2.Rsvps);

        // Using event 1's ID and admin token with event 2's RSVP should not find it.
        var checkIn = await TestHelpers.CheckInAsync(_client, id1, rsvp2.Id, adminToken1);
        Assert.Equal(HttpStatusCode.NotFound, checkIn.StatusCode);
    }

    [Fact]
    public async Task CheckIn_ReturnsNoContentBothTimes_AndKeepsFirstTimestamp_WhenCheckedInTwice()
    {
        var eventObj = await TestHelpers.CreateEventWithTokenAsync(_client, 1);
        var id = eventObj.Id;
        var adminToken = eventObj.AdminToken;

        await TestHelpers.RsvpStatusAsync(_client, id, Guid.NewGuid().ToString("N"));

        var manage = await TestHelpers.ManageAsync(_client, id, adminToken);
        var rsvp = Assert.Single(manage.Rsvps);

        var first = await TestHelpers.CheckInAsync(_client, id, rsvp.Id, adminToken);
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);

        var afterFirst = await TestHelpers.ManageAsync(_client, id, adminToken);
        var firstTimestamp = Assert.Single(afterFirst.Rsvps).CheckedInAt;
        Assert.NotNull(firstTimestamp);

        var second = await TestHelpers.CheckInAsync(_client, id, rsvp.Id, adminToken);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);

        // The second check-in must not overwrite the original time.
        var afterSecond = await TestHelpers.ManageAsync(_client, id, adminToken);
        Assert.Equal(firstTimestamp, Assert.Single(afterSecond.Rsvps).CheckedInAt);
    }
}
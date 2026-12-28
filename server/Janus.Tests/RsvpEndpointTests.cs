using System.Net;
using Janus.Api.Dtos;

public class RsvpEndpointTests: IClassFixture<JanusFactory>
{
    private readonly HttpClient _client;

    public RsvpEndpointTests(JanusFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostRsvp_ReturnsGoing_WhenSpotsAvailable()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);
        string token = Guid.NewGuid().ToString("N");
        
        var response = await TestHelpers.RsvpAsync(_client, id, token);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<RsvpResult>();
        Assert.Equal("Going", body!.Status);
    }

    [Fact]
    public async Task PostRsvp_ReturnsWaitlisted_WhenEventIsFull()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);
        string token1 = Guid.NewGuid().ToString("N");
        string token2 = Guid.NewGuid().ToString("N");
        
        var first = await TestHelpers.RsvpAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await TestHelpers.RsvpAsync(_client, id, token2);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var body = await second.Content.ReadFromJsonAsync<RsvpResult>();
        Assert.Equal("Waitlisted", body!.Status);
    }

    [Fact]
    public async Task PostRsvp_NeverExceedsCapacity_UnderConcurrentRequests()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 3);
        int numGoing = 0;
        int numWaitListed = 0;

        // Create 20 tasks before storing them in an array of 20 responses.
        var tasks = Enumerable.Range(0, 20)
            .Select(_ => TestHelpers.RsvpAsync(_client, id, Tokens.Generate()))
            .ToList();
        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        // First, we need to check that all responses were successful.
        foreach(var res in responses)
        {
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            var body = await res.Content.ReadFromJsonAsync<RsvpResult>();
            if (body!.Status == "Going")
            {
                numGoing++;
            } else if (body!.Status == "Waitlisted")
            {
                numWaitListed++;
            }
        }

        Assert.Equal(3, numGoing);
        Assert.Equal(17, numWaitListed);
    }

    [Fact]
    public async Task PostRsvp_ReturnsUnauthorized_WhenSessionTokenHeaderIsMissing()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);

        // No X-Session-Token header on purpose.
        var request = new HttpRequestMessage(HttpMethod.Post, $"/events/{id}/rsvp");
        request.Content = JsonContent.Create(new RsvpRequest("Test", "test@example.com"));
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    
    [Fact]
    public async Task PostRsvp_Returns409_WhenDuplicateRsvpIsSubmitted()
    {
        var id = await  TestHelpers.CreateEventAsync(_client, 1);

        string token1 = Guid.NewGuid().ToString("N");
        
        var first = await TestHelpers.RsvpAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await TestHelpers.RsvpAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task PostRsvp_ReturnGoing_AfterResubmittingCancelledRsvp()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);

        string token1 = Guid.NewGuid().ToString("N");

        var first = await  TestHelpers.RsvpAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var cancelFirst = await TestHelpers.CancelAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.NoContent, cancelFirst.StatusCode);

        var resubFirst = await TestHelpers.RsvpAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.Created, resubFirst.StatusCode);
        
        var body = await resubFirst.Content.ReadFromJsonAsync<RsvpResult>();
        Assert.Equal("Going", body!.Status);
    }

    [Fact]
    public async Task PostRsvp_AllowsOnlyOne_WhenSameTOkenIsSubmittedConcurrently()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 5);
        string token = Tokens.Generate();

        var tasks = Enumerable.Range(0, 10)
            .Select(_ => TestHelpers.RsvpAsync(_client, id, token))
            .ToList();
        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(9, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task PostRsvp_PlacesReRsvpAtBackOfWaitlist_AfterCancelling()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);
        string token1 = Guid.NewGuid().ToString("N");
        string token2 = Guid.NewGuid().ToString("N");
        string token3 = Guid.NewGuid().ToString("N");

        Assert.Equal("Going", await TestHelpers.RsvpStatusAsync(_client, id, token1));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token2));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token3));

        var cancel2 = await TestHelpers.CancelAsync(_client, id, token2);
        Assert.Equal(HttpStatusCode.NoContent, cancel2.StatusCode);
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token2));

        var cancel1 = await TestHelpers.CancelAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.NoContent, cancel1.StatusCode);

        var rsvp3 = await TestHelpers.GetMyRsvpsAsync(_client, token3);
        Assert.Equal("Going", Assert.Single(rsvp3).Status);

        var rsvp2 = await TestHelpers.GetMyRsvpsAsync(_client, token2);
        Assert.Equal("Waitlisted", Assert.Single(rsvp2).Status);
    }

    [Fact]
    public async Task CancelRsvp_PromotesEarliestWaitlistedPerson_WhenGoingRsvpIsCancelled()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1); // Event with a capacity of 1.
        string token1 = Guid.NewGuid().ToString("N");
        string token2 = Guid.NewGuid().ToString("N");
        string token3 = Guid.NewGuid().ToString("N");

        // Assert statuses for each user for each rsvp'd user.
        Assert.Equal("Going", await TestHelpers.RsvpStatusAsync(_client, id, token1));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token2));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token3));

        // User 1 cancels, so user 2 (first in line) should be promoted and user 3 should not.
        var cancel = await TestHelpers.CancelAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        var rsvps2 = await TestHelpers.GetMyRsvpsAsync(_client, token2);
        Assert.Equal("Going", Assert.Single(rsvps2).Status);

        var rsvps3 = await TestHelpers.GetMyRsvpsAsync(_client, token3);
        Assert.Equal("Waitlisted", Assert.Single(rsvps3).Status);

        // User 1's cancelled RSVP is excluded from /me/rsvps.
        Assert.Empty(await TestHelpers.GetMyRsvpsAsync(_client, token1));
    }

    [Fact]
    public async Task CancelRsvp_PromotesNoOne_WhenWaitlistedRsvpIsCancelled()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1); // Event with a capacity of 1.
        string token1 = Guid.NewGuid().ToString("N");
        string token2 = Guid.NewGuid().ToString("N");
        string token3 = Guid.NewGuid().ToString("N");

        // Assert statuses for each user for each rsvp'd user.
        Assert.Equal("Going", await TestHelpers.RsvpStatusAsync(_client, id, token1));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token2));
        Assert.Equal("Waitlisted", await TestHelpers.RsvpStatusAsync(_client, id, token3));

        // User 2, who's waitlisted cancels. No one should be expected to change.
        var cancel = await TestHelpers.CancelAsync(_client, id, token2);
        Assert.Equal(HttpStatusCode.NoContent, cancel.StatusCode);

        var rsvps1 = await TestHelpers.GetMyRsvpsAsync(_client, token1);
        Assert.Equal("Going", Assert.Single(rsvps1).Status);

        var rsvps3 = await TestHelpers.GetMyRsvpsAsync(_client, token3);
        Assert.Equal("Waitlisted", Assert.Single(rsvps3).Status);

        // User 2's cancelled RSVP is excluded from /me/rsvps.
        Assert.Empty(await TestHelpers.GetMyRsvpsAsync(_client, token2));
    }

    [Fact]
    public async Task CancelRsvp_ReturnsNotFound_WhenUserTriesToCancelMultipleTimes()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);
        string token1 = Guid.NewGuid().ToString("N");

        // User 1 should be going.
        Assert.Equal("Going", await TestHelpers.RsvpStatusAsync(_client, id, token1));

        // Canceling the first time should be successful.
        var cancel1 = await TestHelpers.CancelAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.NoContent, cancel1.StatusCode);

        // Cancelling a second time isn't possible without an active rsvp, should return not found.
        var cancel2 = await TestHelpers.CancelAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.NotFound, cancel2.StatusCode);
    }

    [Fact]
    public async Task CancelRsvp_ReturnsNotFound_OnNoRsvp()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);
        string token1 = Guid.NewGuid().ToString("N");

        // Cancelling on an event the user hasn't RSVP'd to.
        var cancel1 = await TestHelpers.CancelAsync(_client, id, token1);
        Assert.Equal(HttpStatusCode.NotFound, cancel1.StatusCode);
    }

    [Fact]
    public async Task CancelRsvp_ReturnsNotFound_OnNonexistentEvent()
    {
        string token1 = Guid.NewGuid().ToString("N");

        // Attempts to cancel on an event that should (and more than likely not does) not exist.
        var cancel2 = await TestHelpers.CancelAsync(_client, Guid.NewGuid(), token1);
        Assert.Equal(HttpStatusCode.NotFound, cancel2.StatusCode);
    }

    [Fact]
    public async Task CancelRsvp_ReturnsUnauthorized_WhenSessionTokenHeaderIsMissing()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 1);

        // No X-Session-Token header on purpose.
        var request = new HttpRequestMessage(HttpMethod.Delete, $"/events/{id}/rsvp");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Skip for now.
    [Fact]
    public async Task CancelRsvp_PromotesWaitlistOrder_WhenGoingUserCancelConcurrently()
    {
        var id = await TestHelpers.CreateEventAsync(_client, 3);

        // First, we generate 10 tokens worth of users.
        var tokens = Enumerable.Range(0, 10)
            .Select(_ => Tokens.Generate())
            .ToList();

        // RSVP sequentially so A-C take the 3 spots, and D-J enter the waitlist in strict arrival order.
        foreach (var token in tokens)
        {
            var res = await TestHelpers.RsvpAsync(_client, id, token);
            res.EnsureSuccessStatusCode();
        }

        // Taking the first three RSVPs, users A-C should be cancelled, and now D-F should be going, subsequent entries waitlisted.
        var cancelTasks = tokens.Take(3)
            .Select(token => TestHelpers.CancelAsync(_client, id, token))
            .ToList();
        HttpResponseMessage[] cancelResponses = await Task.WhenAll(cancelTasks);

        // Assert the 3 concurrent cancels succeeded
        Assert.All(cancelResponses, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));

        // Check D, E, F (indices 3, 4, 5) which should now be "Going".
        foreach (var token in tokens.Skip(3).Take(3))
        {
            Assert.Equal("Going", await TestHelpers.GetMyStatusAsync(_client, id, token));
        }

        // Check G, H, I, J (indices 6, 7, 8, 9) which should still be "Waitlisted".
        foreach (var token in tokens.Skip(6).Take(4))
        {
            Assert.Equal("Waitlisted", await TestHelpers.GetMyStatusAsync(_client, id, token));
        }

        foreach (var token in tokens.Take(3))
        {
            Assert.Empty(await TestHelpers.GetMyRsvpsAsync(_client, token));
        }
    }

    [Fact]
    public async Task GetMyRsvps_ReturnsUnauthorized_WhenSessionTokenHeaderIsMissing()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/me/rsvps");
        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}

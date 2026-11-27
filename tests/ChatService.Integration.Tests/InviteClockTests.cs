using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;
using Platform.Shared.Testing;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// An invite's time is the service's registered clock, whatever the machine's says: it is created at the clock's now,
/// and it is expired once the clock has passed its deadline.
/// </summary>
[TestFixture]
public sealed class InviteClockTests : ChatWebAppTestBase
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2030, 1, 1, 12, 0, 0, TimeSpan.Zero));

    protected override void ConfigureTestServices(IServiceCollection services) => services.AddSingleton<TimeProvider>(_clock);

    [Test]
    public async Task AnInvite_ShouldExpireByTheServicesClock()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(inviter, invitee);
        using var asInviter = AsPlayer(inviter);
        using var asInvitee = AsPlayer(invitee);

        TestLog.Arrange("an invite created at the clock's now lasts five minutes of it");
        var created = await asInviter.PostAsJsonAsync($"/conversations/{conversationId}/invites", new { inviteeId = invitee });
        var inviteId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("inviteId").GetGuid();
        var invite = await asInvitee.GetFromJsonAsync<JsonElement>($"/invites/{inviteId}");
        invite.GetProperty("expiresAtUtc").GetDateTime().Should().Be(_clock.GetUtcNow().UtcDateTime.AddMinutes(5));

        TestLog.Act("the clock reaches its deadline, and the invitee accepts");
        _clock.Advance(TimeSpan.FromMinutes(5));
        var accepted = await asInvitee.PostAsync($"/invites/{inviteId}/accept", null);

        TestLog.Assert("refused as expired");
        accepted.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await accepted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString().Should().Be("Invite.Expired");
    }
}

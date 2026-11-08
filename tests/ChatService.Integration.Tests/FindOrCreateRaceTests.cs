using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Infrastructure.Data;
using TurnBasedGame.Contracts.ChatService;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// "Find or create" under a real race (requests at once, over HTTP, on PostgreSQL): one conversation per pair and one
/// pending invite per conversation — the unique indexes hold it, the transaction lock turns the loser into a wait (it
/// then finds the winner's row) instead of a unique violation. An expired invite gives way to a new one.
/// </summary>
[TestFixture]
public sealed class FindOrCreateRaceTests : ChatWebAppTestBase
{
    private const int RacersPerSide = 5;

    [Test]
    public async Task StartConversation_RacedByBothPlayers_ShouldCreateOneConversation()
    {
        TestLog.Arrange("two players, each opening the chat with the other several times at once");
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        using var asAlice = AsPlayer(alice);
        using var asBob = AsPlayer(bob);

        TestLog.Act("start the conversation from both sides at the same time");
        var starts = Enumerable.Range(0, RacersPerSide).SelectMany(_ => new[]
        {
            asAlice.PostAsJsonAsync("/conversations", new { otherPlayerId = bob }),
            asBob.PostAsJsonAsync("/conversations", new { otherPlayerId = alice }),
        });
        var responses = await Task.WhenAll(starts);

        TestLog.Assert("every request got the same conversation, and the pair has one");
        var ids = new List<Guid>();
        foreach (var response in responses)
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
            ids.Add((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("conversationId").GetGuid());
        }

        ids.Distinct().Should().ContainSingle();
        (await CountAsync(db => db.Conversations.CountAsync(c => c.Id == ids[0]
            || (c.ParticipantAId == alice && c.ParticipantBId == bob)
            || (c.ParticipantAId == bob && c.ParticipantBId == alice)))).Should().Be(1);
    }

    [Test]
    public async Task CreateInvite_Raced_ShouldLeaveOnePending_AndRefuseTheRestAsConflicts()
    {
        TestLog.Arrange("a conversation, both players inviting the other several times at once");
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, bob);
        using var asAlice = AsPlayer(alice);
        using var asBob = AsPlayer(bob);

        TestLog.Act("create the invites at the same time");
        var creates = Enumerable.Range(0, RacersPerSide).SelectMany(_ => new[]
        {
            asAlice.PostAsJsonAsync($"/conversations/{conversationId}/invites", new { inviteeId = bob }),
            asBob.PostAsJsonAsync($"/conversations/{conversationId}/invites", new { inviteeId = alice }),
        });
        var responses = await Task.WhenAll(creates);

        TestLog.Assert("one invite was created; every other request is a 409 Invite.AlreadyPending, not a 500");
        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        foreach (var refused in responses.Where(r => r.StatusCode != HttpStatusCode.OK))
        {
            refused.StatusCode.Should().Be(HttpStatusCode.Conflict, await refused.Content.ReadAsStringAsync());
            (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString()
                .Should().Be("Invite.AlreadyPending");
        }

        (await CountAsync(db => db.Invites.CountAsync(i => i.ConversationId == conversationId
            && i.Status == InviteStatus.Pending))).Should().Be(1);
    }

    [Test]
    public async Task CreateInvite_OverAnExpiredPendingInvite_ShouldCloseIt_AndCreateTheNewOne()
    {
        TestLog.Arrange("a pending invite whose time is up — still Pending, as expiry is lazy");
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, bob);
        var expiredId = await SeedInviteAsync(conversationId, alice, bob);
        await ExpireAsync(expiredId);

        TestLog.Act("invite again");
        using var asBob = AsPlayer(bob);
        var response = await asBob.PostAsJsonAsync($"/conversations/{conversationId}/invites", new { inviteeId = alice });

        TestLog.Assert("the new invite is pending, the old one Expired, and its expiry went out as an event");
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var newId = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("inviteId").GetGuid();

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        (await db.Invites.SingleAsync(i => i.Id == expiredId)).Status.Should().Be(InviteStatus.Expired);
        (await db.Invites.SingleAsync(i => i.Id == newId)).Status.Should().Be(InviteStatus.Pending);
        (await db.Set<OutboxMessage>().AnyAsync(m => m.MessageType.Contains(nameof(InviteExpiredEvent))
            && m.Body.Contains(expiredId.ToString()))).Should().BeTrue();
    }

    private async Task<int> CountAsync(Func<ChatDbContext, Task<int>> count)
    {
        using var scope = Factory.Services.CreateScope();
        return await count(scope.ServiceProvider.GetRequiredService<ChatDbContext>());
    }

    /// <summary>Moves an invite's deadline into the past — the state a pending invite is in once its time is up.</summary>
    private async Task ExpireAsync(Guid inviteId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var invite = await db.Invites.SingleAsync(i => i.Id == inviteId);
        db.Entry(invite).Property(i => i.ExpiresAtUtc).CurrentValue = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }
}

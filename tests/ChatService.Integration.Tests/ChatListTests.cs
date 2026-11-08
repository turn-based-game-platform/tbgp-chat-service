using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Application.Commands.AcceptInvite;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;
using TurnBasedGame.ChatService.Infrastructure.Data.Configurations;
using TurnBasedGame.ChatService.Infrastructure.Repositories;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// The chat's lists: the message feed (players' and admins') read by cursor, "my invites" — only the active ones — and
/// the indexes that serve them, by name.
/// </summary>
[TestFixture]
public sealed class ChatListTests : ChatWebAppTestBase
{
    [Test]
    public async Task Messages_ShouldWalkEveryMessageOnce_NewestFirst_WhileMessagesArrive()
    {
        TestLog.Arrange("a conversation with seven messages");
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        var seeded = new List<Guid>();
        for (var i = 0; i < 7; i++)
        {
            seeded.Add(await SeedMessageAsync(conversationId, alice, $"message {i}"));
        }

        TestLog.Act("scroll back three at a time, a new message arriving after each page");
        using var client = AsPlayer(alice);
        var walked = await ListChecks.WalkAsync(
            cursor => PageAsync<MessageRow>(client, $"/conversations/{conversationId}/messages?limit=3" + Before(cursor)),
            message => message.Id,
            betweenPages: () => SeedMessageAsync(conversationId, alice, "arrived meanwhile"));

        TestLog.Assert("every message that existed is read once, newest first");
        walked.Select(m => m.Id).Should().Contain(seeded);
        walked.Select(m => m.Id).Should().BeInDescendingOrder();
    }

    [Test]
    public async Task MessageFeeds_ShouldRefuseABadLimitSortOrCursor_UnderItsField()
    {
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        using var player = AsPlayer(alice);
        var messages = $"/conversations/{conversationId}/messages";

        (await ErrorAsync(player, $"{messages}?limit=0")).Field.Should().Be("limit");
        (await ErrorAsync(player, $"{messages}?limit=101")).Field.Should().Be("limit");
        (await ErrorAsync(player, $"{messages}?sort=sentAt")).Should().Be(("sort", ListErrorCodes.SortNotAllowed));

        // A cursor of another order is not this feed's: it is refused under the parameter it was sent in.
        var foreign = new PageCursor("name,id", [JsonSerializer.SerializeToElement("a")], Guid.CreateVersion7()).Encode();
        (await ErrorAsync(player, $"{messages}?before={Uri.EscapeDataString(foreign)}"))
            .Should().Be(("before", ListErrorCodes.InvalidCursor));

        using var admin = AsAdmin(Guid.CreateVersion7());
        (await ErrorAsync(admin, $"/admin{messages}?limit=0")).Field.Should().Be("limit");
    }

    [Test]
    public async Task MyInvites_ShouldListOnlyTheActiveOnes_SentAndReceived_NewestFirst()
    {
        TestLog.Arrange("Alice: an invite received and one sent, both pending; one accepted; one past its time");
        var alice = Guid.CreateVersion7();
        var received = await InviteAsync(Guid.CreateVersion7(), alice);
        var sent = await InviteAsync(alice, Guid.CreateVersion7());
        var accepted = await InviteAsync(Guid.CreateVersion7(), alice);
        var expired = await InviteAsync(alice, Guid.CreateVersion7());
        using (var scope = Factory.Services.CreateScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            (await mediator.Send(new AcceptInviteCommand(accepted, alice))).IsSuccess.Should().BeTrue();
        }

        await ExpireAsync(expired);

        TestLog.Act("Alice lists her invites");
        using var client = AsPlayer(alice);
        var response = await client.GetAsync("/invites/mine");

        TestLog.Assert("only the two active ones, the newest first");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var invites = (await response.Content.ReadFromJsonAsync<List<InviteRow>>())!;
        invites.Select(i => i.Id).Should().BeEquivalentTo([received, sent]);
        invites.Select(i => i.Id).Should().BeInDescendingOrder();
        invites.Should().OnlyContain(i => i.Status == nameof(InviteStatus.Pending));
    }

    [Test]
    public async Task ListQueries_ShouldBeServedByTheirIndexes()
    {
        // Which index the planner takes depends on the statistics, so the tables hold what live ones would — messages
        // spread over many conversations (with a few conversations, each a large share of the table, the planner walks the
        // primary key back and filters by conversation instead), invites mostly resolved — vacuumed and analyzed as
        // autovacuum keeps them.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var conversations = Enumerable.Range(0, 200).Select(_ => Conversation.Create(Guid.CreateVersion7(), Guid.CreateVersion7())).ToList();
        db.Conversations.AddRange(conversations);
        foreach (var conversation in conversations)
        {
            for (var i = 0; i < 12; i++)
            {
                db.Messages.Add(Message.Create(conversation.Id, conversation.ParticipantAId, $"message {i}"));
            }
        }

        var players = Enumerable.Range(0, 200).Select(_ => Guid.CreateVersion7()).ToList();
        for (var i = 0; i < 2000; i++)
        {
            var invitee = players[(i + 1) % players.Count];
            var invite = Invite.Create(Guid.CreateVersion7(), players[i % players.Count], invitee);
            if (i % 10 != 0)
            {
                invite.Decline(invitee);
            }

            db.Invites.Add(invite);
        }

        await db.SaveChangesAsync();
        foreach (var table in new[] { typeof(Message), typeof(Invite) })
        {
            // A table name cannot be a parameter; it comes from the model, not from input.
            var analyze = "VACUUM ANALYZE " + db.Model.FindEntityType(table)!.GetTableName();
            await db.Database.ExecuteSqlRawAsync(analyze);
        }

        var feed = conversations[0].Id;
        foreach (var sort in new[] { "-id", "id" })
        {
            var first = await ChatListQueries.MessageFeed(db, feed, includeDeleted: false)
                .ToCursorPageAsync(ChatListQueries.Messages, new CursorPageRequest(5, Sort: sort));
            var cursor = sort.StartsWith('-') ? new CursorPageRequest(5, Before: first.NextCursor, Sort: sort)
                : new CursorPageRequest(5, After: first.NextCursor, Sort: sort);
            foreach (var request in new[] { new CursorPageRequest(5, Sort: sort), cursor })
            {
                foreach (var includeDeleted in new[] { false, true })
                {
                    await ListChecks.AssertIndexedAsync(db,
                        ChatListQueries.MessageFeed(db, feed, includeDeleted).ToCursorQuery(ChatListQueries.Messages, request),
                        "messages", MessageConfiguration.FeedIndex);
                }
            }
        }

        // Sent or received: the two partial indexes together (a bitmap of both), not the pending invites of everyone.
        var plan = await ListChecks.AssertIndexedAsync(db,
            ChatListQueries.ActiveInvites(db, players[0], DateTime.UtcNow, ChatLists.MyInvitesLimit),
            "invites", InviteConfiguration.PendingByInviterIndex);
        ListChecks.PlanUsesIndex(plan, InviteConfiguration.PendingByInviteeIndex).Should().BeTrue(plan);
    }

    private static string Before(string? cursor) => cursor is null ? string.Empty : $"&before={Uri.EscapeDataString(cursor)}";

    private async Task<Guid> InviteAsync(Guid inviter, Guid invitee)
        => await SeedInviteAsync(await SeedConversationAsync(inviter, invitee), inviter, invitee);

    /// <summary>Moves an invite's deadline into the past — the state a pending invite is in once its time is up.</summary>
    private async Task ExpireAsync(Guid inviteId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var invite = await db.Invites.SingleAsync(i => i.Id == inviteId);
        db.Entry(invite).Property(i => i.ExpiresAtUtc).CurrentValue = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    private static async Task<CursorPage<T>> PageAsync<T>(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<CursorPage<T>>())!;
    }

    private static async Task<(string Field, string Code)> ErrorAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateArray().Single();
        return (error.GetProperty("field").GetString()!, error.GetProperty("code").GetString()!);
    }

    private sealed record MessageRow(Guid Id, Guid? SenderId, string Body, bool IsDeleted);

    private sealed record InviteRow(Guid Id, Guid InviterId, Guid InviteeId, string Status);
}

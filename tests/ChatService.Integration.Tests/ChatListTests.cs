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
/// the indexes that serve them and the chat's lookups by key (a player's conversations, a pair's, a conversation's
/// pending invite), by name.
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

        await ExpireInviteAsync(expired);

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
    public async Task MessageAndInviteQueries_ShouldBeServedByTheirIndexes()
    {
        // Which index the planner takes depends on the statistics, so the tables hold what live ones would — messages
        // spread over many conversations (with a few conversations, each a large share of the table, the planner walks the
        // primary key back and filters by conversation instead), invites mostly resolved — vacuumed and analyzed as
        // autovacuum keeps them.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var conversations = Enumerable.Range(0, 200).Select(_ => Conversation.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), DateTime.UtcNow)).ToList();
        db.Conversations.AddRange(conversations);
        foreach (var conversation in conversations)
        {
            for (var i = 0; i < 12; i++)
            {
                db.Messages.Add(Message.Create(conversation.Id, conversation.ParticipantAId, $"message {i}", DateTime.UtcNow));
            }
        }

        // Ten invites in each conversation, the first of them still pending: one pending invite a conversation, as the
        // database holds it.
        var players = Enumerable.Range(0, 200).Select(_ => Guid.CreateVersion7()).ToList();
        for (var i = 0; i < 2000; i++)
        {
            var invitee = players[(i + 1) % players.Count];
            var invite = Invite.Create(conversations[i / 10].Id, players[i % players.Count], invitee, DateTime.UtcNow);
            if (i % 10 != 0)
            {
                invite.Decline(invitee, DateTime.UtcNow);
            }

            db.Invites.Add(invite);
        }

        await db.SaveChangesAsync();
        await VacuumAnalyzeAsync(db, typeof(Message), typeof(Invite));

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

        // A conversation's pending invite, which a new invite looks for: the partial unique index that holds one.
        await ListChecks.AssertIndexedAsync(db, ChatListQueries.PendingInviteOf(db, conversations[0].Id),
            "invites", InviteConfiguration.OnePendingIndex);
    }

    [Test]
    public async Task ConversationQueries_ShouldBeServedByTheirIndexes()
    {
        // Each player in twenty conversations — with the ten players after them and the ten before — so a player sits first
        // in some and second in others, as live players do; the table vacuumed and analyzed as autovacuum keeps it.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var players = Enumerable.Range(0, 200).Select(_ => Guid.CreateVersion7()).ToList();
        db.Conversations.AddRange(players.SelectMany((player, i) => Enumerable.Range(1, 10)
            .Select(step => Conversation.Create(player, players[(i + step) % players.Count], DateTime.UtcNow))));
        await db.SaveChangesAsync();
        await VacuumAnalyzeAsync(db, typeof(Conversation));
        var player = players[100];

        // On either seat: the pair's index for the first, the second seat's own — both read, a bitmap of the two.
        var plan = await ListChecks.AssertIndexedAsync(db, ChatListQueries.ConversationsOf(db, player),
            "conversations", ConversationConfiguration.PairIndex);
        ListChecks.PlanUsesIndex(plan, ConversationConfiguration.SecondSeatIndex).Should().BeTrue(plan);

        // A pair, given in either order: one equality on the pair's unique index.
        await ListChecks.AssertIndexedAsync(db, ChatListQueries.ConversationOfPair(db, player, players[99]),
            "conversations", ConversationConfiguration.PairIndex);
    }

    private static async Task VacuumAnalyzeAsync(ChatDbContext db, params Type[] entities)
    {
        foreach (var entity in entities)
        {
            // A table name cannot be a parameter; it comes from the model, not from input.
            var analyze = "VACUUM ANALYZE " + db.Model.FindEntityType(entity)!.GetTableName();
            await db.Database.ExecuteSqlRawAsync(analyze);
        }
    }

    private static string Before(string? cursor) => cursor is null ? string.Empty : $"&before={Uri.EscapeDataString(cursor)}";

    private async Task<Guid> InviteAsync(Guid inviter, Guid invitee)
        => await SeedInviteAsync(await SeedConversationAsync(inviter, invitee), inviter, invitee);

    private static async Task<CursorPage<T>> PageAsync<T>(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<CursorPage<T>>())!;
    }

    private static async Task<(string Field, string Code)> ErrorAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "General.Validation");
        var error = problem.GetProperty("errors").EnumerateArray().Single();
        return (error.GetProperty("field").GetString()!, error.GetProperty("code").GetString()!);
    }

    private sealed record MessageRow(Guid Id, Guid? SenderId, string Body, bool IsDeleted);

    private sealed record InviteRow(Guid Id, Guid InviterId, Guid InviteeId, string Status);
}

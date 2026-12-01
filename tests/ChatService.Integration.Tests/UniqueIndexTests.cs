using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Infrastructure.Data;
using TurnBasedGame.ChatService.Infrastructure.Data.Configurations;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// One conversation per pair and one pending invite per conversation are held by the database itself — its unique
/// indexes — whatever path writes the second: the commands' transaction lock only turns a race into a wait.
/// </summary>
[TestFixture]
public sealed class UniqueIndexTests : ChatWebAppTestBase
{
    [Test]
    public async Task ASecondConversationOfAPair_ShouldBeRefusedByTheDatabase()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        await SeedConversationAsync(alice, bob);

        // The pair in the other order: a conversation stores it in one, so it is the same pair.
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        db.Conversations.Add(Conversation.Create(bob, alice, DateTime.UtcNow));

        await ShouldBeRefusedAsADuplicateAsync(db, ConversationConfiguration.PairIndex);
    }

    [Test]
    public async Task ASecondPendingInviteOfAConversation_ShouldBeRefusedByTheDatabase()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, bob);
        await SeedInviteAsync(conversationId, alice, bob);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        db.Invites.Add(Invite.Create(conversationId, bob, alice, DateTime.UtcNow));

        await ShouldBeRefusedAsADuplicateAsync(db, InviteConfiguration.OnePendingIndex);
    }

    private static async Task ShouldBeRefusedAsADuplicateAsync(ChatDbContext db, string index)
    {
        var refusal = (await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>())
            .Which.InnerException.Should().BeOfType<PostgresException>().Subject;

        refusal.SqlState.Should().Be(PostgresErrorCodes.UniqueViolation);
        refusal.ConstraintName.Should().Be(index);
    }
}

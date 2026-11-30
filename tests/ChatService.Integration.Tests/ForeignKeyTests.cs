using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using NUnit.Framework;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// A row that names another row of this service's database is held to it by the database itself: an invite to its
/// conversation, an invite's history to its invite — an orphan is refused, whatever path writes it.
/// </summary>
[TestFixture]
public sealed class ForeignKeyTests : ChatWebAppTestBase
{
    [Test]
    public async Task AnInviteOfNoConversation_ShouldBeRefusedByTheDatabase()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        db.Invites.Add(Invite.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), DateTime.UtcNow));

        await ShouldBeRefusedAsAnOrphanAsync(db);
    }

    [Test]
    public async Task AHistoryEntryOfNoInvite_ShouldBeRefusedByTheDatabase()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        db.InviteStatusHistory.Add(InviteStatusHistory.Record(Guid.CreateVersion7(), null, InviteStatus.Pending, null, DateTime.UtcNow));

        await ShouldBeRefusedAsAnOrphanAsync(db);
    }

    private static async Task ShouldBeRefusedAsAnOrphanAsync(ChatDbContext db) =>
        (await FluentActions.Awaiting(() => db.SaveChangesAsync()).Should().ThrowAsync<DbUpdateException>())
            .Which.InnerException.Should().BeOfType<PostgresException>()
            .Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
}

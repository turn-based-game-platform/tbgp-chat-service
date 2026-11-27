using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// The invite's journal holds every transition the save carries, each once: a transition recorded before the invite's
/// first save is not lost, and a second save of the same context writes nothing twice.
/// </summary>
[TestFixture]
public sealed class InviteHistoryTests : ChatWebAppTestBase
{
    [Test]
    public async Task EveryTransitionOfOneSave_ShouldBeJournalled_Once()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        var invite = Invite.Create(await SeedConversationAsync(inviter, invitee), inviter, invitee, DateTime.UtcNow);
        invite.Decline(invitee, DateTime.UtcNow);

        TestLog.Act("an invite created and declined is saved, then saved again");
        await using (var scope = Factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
            db.Invites.Add(invite);
            await db.SaveChangesAsync();
            await db.SaveChangesAsync();
        }

        TestLog.Assert("its journal holds both transitions, once each");
        await using var read = Factory.Services.CreateAsyncScope();
        var journal = await read.ServiceProvider.GetRequiredService<ChatDbContext>().InviteStatusHistory
            .Where(h => h.InviteId == invite.Id)
            .Select(h => h.ToStatus)
            .ToListAsync();
        journal.Should().BeEquivalentTo([InviteStatus.Pending, InviteStatus.Declined]);
    }
}

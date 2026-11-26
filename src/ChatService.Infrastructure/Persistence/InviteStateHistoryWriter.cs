using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Platform.Shared.Infrastructure.Persistence;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure.Persistence;

/// <summary>
/// Writes invite state transitions to the append-only <c>invite_status_history</c>
/// journal. Invoked by the platform <see cref="StateHistoryInterceptor"/> for every
/// added/modified <see cref="Invite"/> (an <c>IStatefulEntity</c>).
/// </summary>
public sealed class InviteStateHistoryWriter : IStateHistoryWriter
{
    public Task WriteTransitionAsync(DbContext context, EntityEntry entry, CancellationToken ct)
    {
        if (entry.Entity is not Invite invite)
        {
            return Task.CompletedTask;
        }

        // The aggregate holds only the transitions of this unit of work (its journal is never loaded with it): each one
        // the context does not track yet is new. The tracker answers, not the database — a second save of the same
        // context finds them tracked and writes nothing twice.
        var journal = ((ChatDbContext)context).InviteStatusHistory;
        foreach (var transition in invite.History)
        {
            if (context.Entry(transition).State == EntityState.Detached)
            {
                journal.Add(transition);
            }
        }

        return Task.CompletedTask;
    }
}

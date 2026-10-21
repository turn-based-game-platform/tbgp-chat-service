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
    public async Task WriteTransitionAsync(DbContext context, EntityEntry entry, CancellationToken ct)
    {
        if (entry.Entity is not Invite invite)
        {
            return;
        }

        // Only the newest transition (the last one recorded in the aggregate) is new.
        var history = invite.History;
        if (history.Count == 0)
        {
            return;
        }

        var latest = history.Last();
        var db = (ChatDbContext)context;

        // Skip if this transition row is already tracked (idempotency).
        if (await db.InviteStatusHistory.AnyAsync(h => h.Id == latest.Id, ct))
        {
            return;
        }

        await db.InviteStatusHistory.AddAsync(latest, ct);
    }
}

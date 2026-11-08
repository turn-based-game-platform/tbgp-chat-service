using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IInviteRepository
{
    Task<Invite?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Invite?> GetPendingByConversationAsync(Guid conversationId, CancellationToken ct = default);

    /// <summary>
    /// Holds the lock on a conversation's invites until the command commits: a second invite at the same moment waits
    /// for the first, then finds it pending. Needs the command's transaction.
    /// </summary>
    Task LockInvitesAsync(Guid conversationId, CancellationToken ct = default);

    Task<List<Invite>> GetByPlayerIdAsync(Guid playerId, CancellationToken ct = default);
    Task AddAsync(Invite invite, CancellationToken ct = default);
}

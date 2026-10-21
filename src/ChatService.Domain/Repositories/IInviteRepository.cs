using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IInviteRepository
{
    Task<Invite?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Invite?> GetPendingByConversationAsync(Guid conversationId, CancellationToken ct = default);
    Task<List<Invite>> GetExpiredPendingAsync(CancellationToken ct = default);
    Task<List<Invite>> GetByPlayerIdAsync(Guid playerId, CancellationToken ct = default);
    Task AddAsync(Invite invite, CancellationToken ct = default);
}

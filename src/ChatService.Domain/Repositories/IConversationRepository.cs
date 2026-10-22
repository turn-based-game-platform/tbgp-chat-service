using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IConversationRepository
{
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<Conversation>> GetByParticipantIdAsync(Guid playerId, CancellationToken ct = default);
    Task<Conversation?> GetByParticipantsAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default);
    Task AddAsync(Conversation conversation, CancellationToken ct = default);
}

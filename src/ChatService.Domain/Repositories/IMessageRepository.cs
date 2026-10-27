using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IMessageRepository
{
    Task<List<Message>> GetByConversationIdAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountByConversationIdAsync(Guid conversationId, CancellationToken ct = default);

    // Admin monitoring: include soft-deleted messages (bypass the query filter) so moderators
    // can still see what was removed.
    Task<List<Message>> GetByConversationIdIncludingDeletedAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountByConversationIdIncludingDeletedAsync(Guid conversationId, CancellationToken ct = default);
}

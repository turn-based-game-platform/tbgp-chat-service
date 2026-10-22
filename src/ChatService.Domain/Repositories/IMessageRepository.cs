using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IMessageRepository
{
    Task<List<Message>> GetByConversationIdAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default);
    Task<int> CountByConversationIdAsync(Guid conversationId, CancellationToken ct = default);
}

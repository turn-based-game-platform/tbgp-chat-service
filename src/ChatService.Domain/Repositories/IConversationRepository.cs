using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IConversationRepository
{
    Task<Conversation?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Loads the conversation with only the single target message included (ignoring the
    /// soft-delete filter, so a repeat delete stays idempotent). For the delete-message use case.
    /// </summary>
    Task<Conversation?> GetWithMessageAsync(Guid conversationId, Guid messageId, CancellationToken ct = default);

    Task<List<Conversation>> GetByParticipantIdAsync(Guid playerId, CancellationToken ct = default);

    /// <summary>The conversation of a pair, given in either order.</summary>
    Task<Conversation?> GetByParticipantsAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default);

    /// <summary>
    /// Holds the pair's lock until the command commits: a second start for the same pair (both players open their
    /// chat, a double submit) waits for the first, then finds its conversation. Needs the command's transaction.
    /// </summary>
    Task LockPairAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default);

    Task AddAsync(Conversation conversation, CancellationToken ct = default);
}

using Platform.Shared.Kernel.Paging;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Repositories;

public interface IMessageRepository
{
    /// <summary>A page of a conversation's messages, in the order <see cref="ChatLists.MessageSorts"/> allows.</summary>
    Task<CursorPage<Message>> GetPageAsync(Guid conversationId, CursorPageRequest page, CancellationToken ct = default);

    /// <summary>
    /// The same feed for admin monitoring: soft-deleted messages included (past the query filter), so moderators can
    /// still see what was removed.
    /// </summary>
    Task<CursorPage<Message>> GetPageIncludingDeletedAsync(Guid conversationId, CursorPageRequest page, CancellationToken ct = default);
}

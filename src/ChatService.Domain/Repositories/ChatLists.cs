using Platform.Shared.Kernel.Paging;

namespace TurnBasedGame.ChatService.Domain.Repositories;

/// <summary>The orders and bounds the chat lists declare — each order backed by an index.</summary>
public static class ChatLists
{
    /// <summary>
    /// A conversation's messages: a feed by id — a UUIDv7, so in the order the messages were sent — newest first; a chat
    /// scrolls back with <c>before</c> and, after a reconnect, reads what arrived with <c>after</c> its first message.
    /// </summary>
    public static readonly ListSortSpec MessageSorts = new([], "-" + ListSort.Id);

    /// <summary>
    /// The most invites "my invites" lists. It is a bounded list, not a feed: only the active invites, and an invite is
    /// active for minutes; the newest come first.
    /// </summary>
    public const int MyInvitesLimit = ListLimits.MaxLimit;
}

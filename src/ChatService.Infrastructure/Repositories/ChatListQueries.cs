using Microsoft.EntityFrameworkCore;
using Platform.Shared.Infrastructure.Persistence;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure.Repositories;

/// <summary>
/// The chat lists' queries, each served by an index (<c>lists.en.md</c>) — built here so that the repositories run
/// them and the list test checks the very same SQL.
/// </summary>
public static class ChatListQueries
{
    /// <summary>The message feed's order, mapped to the message's id.</summary>
    public static readonly ListSpec<Message> Messages = new(ChatLists.MessageSorts, m => m.Id);

    /// <summary>
    /// A conversation's messages — served by <see cref="Data.Configurations.MessageConfiguration.FeedIndex"/>. Players
    /// never see a deleted message (the query filter); admin monitoring reads them too.
    /// </summary>
    public static IQueryable<Message> MessageFeed(ChatDbContext context, Guid conversationId, bool includeDeleted)
    {
        var messages = includeDeleted ? context.Messages.IgnoreQueryFilters() : context.Messages;
        return messages.AsNoTracking().Where(m => m.ConversationId == conversationId);
    }

    /// <summary>
    /// A player's active invites, sent and received: pending and before their deadline, newest first, at most
    /// <paramref name="limit"/> — served by the partial indexes of the pending invites by inviter and by invitee
    /// (<see cref="Data.Configurations.InviteConfiguration.PendingByInviterIndex"/>,
    /// <see cref="Data.Configurations.InviteConfiguration.PendingByInviteeIndex"/>).
    /// </summary>
    public static IQueryable<Invite> ActiveInvites(ChatDbContext context, Guid playerId, DateTime now, int limit)
        => context.Invites.AsNoTracking()
            .Where(i => i.Status == InviteStatus.Pending && i.ExpiresAtUtc > now
                && (i.InviterId == playerId || i.InviteeId == playerId))
            .OrderByDescending(i => i.Id)
            .Take(limit);
}

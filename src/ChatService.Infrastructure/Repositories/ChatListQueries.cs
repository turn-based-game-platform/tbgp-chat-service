using Microsoft.EntityFrameworkCore;
using Platform.Shared.Infrastructure.Persistence;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure.Repositories;

/// <summary>
/// The chat's queries an index must serve — its lists and its lookups by key — built here so that the repositories run
/// them and the list test checks the very same SQL.
/// </summary>
public static class ChatListQueries
{
    /// <summary>
    /// A player's conversations, the newest first: the player sits on either seat, so the pair's index serves the first
    /// (<see cref="Data.Configurations.ConversationConfiguration.PairIndex"/>, its leading column) and the second seat's
    /// its own (<see cref="Data.Configurations.ConversationConfiguration.SecondSeatIndex"/>), read together.
    /// </summary>
    public static IQueryable<Conversation> ConversationsOf(ChatDbContext context, Guid playerId)
        => context.Conversations.AsNoTracking()
            .Where(c => c.ParticipantAId == playerId || c.ParticipantBId == playerId)
            .OrderByDescending(c => c.CreatedAtUtc);

    /// <summary>
    /// The conversation of a pair, given in either order: one equality on the pair's unique index
    /// (<see cref="Data.Configurations.ConversationConfiguration.PairIndex"/>), as the pair is stored in one order.
    /// </summary>
    public static IQueryable<Conversation> ConversationOfPair(ChatDbContext context, Guid playerAId, Guid playerBId)
    {
        var (first, second) = Conversation.OrderPair(playerAId, playerBId);
        return context.Conversations.Where(c => c.ParticipantAId == first && c.ParticipantBId == second);
    }

    /// <summary>
    /// A conversation's pending invite, tracked — a command may expire it: served by the partial unique index that holds
    /// one pending invite per conversation (<see cref="Data.Configurations.InviteConfiguration.OnePendingIndex"/>).
    /// </summary>
    public static IQueryable<Invite> PendingInviteOf(ChatDbContext context, Guid conversationId)
        => context.Invites.Where(i => i.ConversationId == conversationId && i.Status == InviteStatus.Pending);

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

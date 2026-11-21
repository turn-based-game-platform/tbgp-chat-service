using Microsoft.Extensions.Logging;

namespace TurnBasedGame.ChatService.Application.Logging;

/// <summary>
/// The chat's business events, for operations (source-generated, <c>[LoggerMessage]</c>): an invite created, accepted,
/// declined, cancelled or expired, and an admin's broadcast. A line names what it is about by id; who acted is the
/// request's own <c>UserId</c>, which the platform's log enricher adds to every line of a request; that the command went
/// through is the platform's own line (<c>LoggingBehavior</c>). No line carries content: a message's text and a
/// broadcast's body never reach the logs. A line is written before the command commits; a commit that fails after it is
/// logged as the command's failure, next in the same trace.
/// </summary>
public static partial class ChatLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Invite {InviteId} created in conversation {ConversationId} for player {InviteeId}")]
    public static partial void InviteCreated(ILogger logger, Guid inviteId, Guid conversationId, Guid inviteeId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Invite {InviteId} in conversation {ConversationId} accepted")]
    public static partial void InviteAccepted(ILogger logger, Guid inviteId, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Invite {InviteId} in conversation {ConversationId} declined")]
    public static partial void InviteDeclined(ILogger logger, Guid inviteId, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Invite {InviteId} in conversation {ConversationId} cancelled")]
    public static partial void InviteCancelled(ILogger logger, Guid inviteId, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Invite {InviteId} in conversation {ConversationId} expired")]
    public static partial void InviteExpired(ILogger logger, Guid inviteId, Guid conversationId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Admin broadcast sent to conversation {ConversationId}")]
    public static partial void AdminBroadcastSent(ILogger logger, Guid conversationId);
}

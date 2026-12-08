using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Domain.Errors;

/// <summary>
/// The refusals of the domain, each with its code as a constant — what a route names in the API document and a client
/// branches on. That a player talks to or invites themselves the request's validators refuse, under the field.
/// </summary>
public static class DomainErrors
{
    public static class Conversation
    {
        public const string NotFoundCode = "Conversation.NotFound";
        public const string NotParticipantCode = "Conversation.NotParticipant";

        /// <summary>
        /// The conversation is missing — or is not the caller's: the same answer, so a caller learns nothing of the
        /// conversations of others, not even that one exists.
        /// </summary>
        public static Error NotFound(Guid conversationId) =>
            new(NotFoundCode, $"Conversation '{conversationId}' was not found.",
                new Dictionary<string, object> { ["conversationId"] = conversationId }, DomainErrorKind.NotFound);

        /// <summary>The player a participant names (an invitee) is not in the conversation, which the caller is.</summary>
        public static Error NotParticipant(Guid conversationId, Guid playerId) =>
            new(NotParticipantCode, $"Player '{playerId}' is not a participant of conversation '{conversationId}'.",
                new Dictionary<string, object> { ["conversationId"] = conversationId, ["playerId"] = playerId }, DomainErrorKind.NotFound);
    }

    public static class Message
    {
        public const string NotFoundCode = "Message.NotFound";
        public const string NotSenderCode = "Message.NotSender";

        public static Error NotFound(Guid messageId) =>
            new(NotFoundCode, $"Message '{messageId}' was not found.",
                new Dictionary<string, object> { ["messageId"] = messageId }, DomainErrorKind.NotFound);

        public static Error NotSender(Guid messageId) =>
            new(NotSenderCode, $"Only the sender can delete message '{messageId}'.",
                new Dictionary<string, object> { ["messageId"] = messageId }, DomainErrorKind.Forbidden);
    }

    public static class Invite
    {
        public const string NotFoundCode = "Invite.NotFound";
        public const string NotPendingCode = "Invite.NotPending";
        public const string NotInviteeCode = "Invite.NotInvitee";
        public const string NotInviterCode = "Invite.NotInviter";
        public const string ExpiredCode = "Invite.Expired";
        public const string AlreadyPendingCode = "Invite.AlreadyPending";

        /// <summary>The invite is missing — or is not the caller's: the same answer.</summary>
        public static Error NotFound(Guid inviteId) =>
            new(NotFoundCode, $"Invite '{inviteId}' was not found.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.NotFound);

        public static Error NotPending(Guid inviteId) =>
            new(NotPendingCode, $"Invite '{inviteId}' is not in Pending status.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Conflict);

        public static Error NotInvitee(Guid inviteId) =>
            new(NotInviteeCode, $"Player is not the invitee of invite '{inviteId}'.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Forbidden);

        public static Error NotInviter(Guid inviteId) =>
            new(NotInviterCode, $"Player is not the inviter of invite '{inviteId}'.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Forbidden);

        public static Error Expired(Guid inviteId) =>
            new(ExpiredCode, $"Invite '{inviteId}' has expired.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Conflict);

        public static Error AlreadyPending(Guid conversationId) =>
            new(AlreadyPendingCode, $"A pending invite already exists for conversation '{conversationId}'.",
                new Dictionary<string, object> { ["conversationId"] = conversationId }, DomainErrorKind.Conflict);
    }
}

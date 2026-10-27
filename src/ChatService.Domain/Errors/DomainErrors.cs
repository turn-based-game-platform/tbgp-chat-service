using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Domain.Errors;

public static class DomainErrors
{
    public static class Conversation
    {
        public static Error NotFound(Guid conversationId) =>
            new("Conversation.NotFound", $"Conversation '{conversationId}' was not found.",
                new Dictionary<string, object> { ["conversationId"] = conversationId }, DomainErrorKind.NotFound);

        // Deliberately NotFound (404), not Forbidden (403): we never reveal that a conversation the
        // caller is not part of exists (anti-enumeration of other players' conversations).
        public static Error NotParticipant(Guid conversationId, Guid playerId) =>
            new("Conversation.NotParticipant", $"Player '{playerId}' is not a participant of conversation '{conversationId}'.",
                new Dictionary<string, object> { ["conversationId"] = conversationId, ["playerId"] = playerId }, DomainErrorKind.NotFound);

        public static Error SelfConversation() =>
            new("Conversation.SelfConversation", "A player cannot start a conversation with themselves.",
                kind: DomainErrorKind.Validation);
    }

    public static class Message
    {
        // Codes are constants so callers can match them without magic strings.
        public const string NotFoundCode = "Message.NotFound";
        public const string NotSenderCode = "Message.NotSender";

        public static Error BodyEmpty() =>
            new("Message.BodyEmpty", "Message body cannot be empty.", kind: DomainErrorKind.Validation);

        public static Error BodyTooLong(int length) =>
            new("Message.BodyTooLong", $"Message body is too long ({length} chars, max 2000).",
                new Dictionary<string, object> { ["length"] = length, ["maxLength"] = 2000 }, DomainErrorKind.Validation);

        public static Error NotFound(Guid messageId) =>
            new(NotFoundCode, $"Message '{messageId}' was not found.",
                new Dictionary<string, object> { ["messageId"] = messageId }, DomainErrorKind.NotFound);

        public static Error NotSender(Guid messageId) =>
            new(NotSenderCode, $"Only the sender can delete message '{messageId}'.",
                new Dictionary<string, object> { ["messageId"] = messageId }, DomainErrorKind.Forbidden);
    }

    public static class Invite
    {
        public static Error NotFound(Guid inviteId) =>
            new("Invite.NotFound", $"Invite '{inviteId}' was not found.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.NotFound);

        public static Error NotPending(Guid inviteId) =>
            new("Invite.NotPending", $"Invite '{inviteId}' is not in Pending status.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Conflict);

        public static Error NotInvitee(Guid inviteId) =>
            new("Invite.NotInvitee", $"Player is not the invitee of invite '{inviteId}'.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Forbidden);

        public static Error NotInviter(Guid inviteId) =>
            new("Invite.NotInviter", $"Player is not the inviter of invite '{inviteId}'.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Forbidden);

        public static Error Expired(Guid inviteId) =>
            new("Invite.Expired", $"Invite '{inviteId}' has expired.",
                new Dictionary<string, object> { ["inviteId"] = inviteId }, DomainErrorKind.Conflict);

        public static Error AlreadyPending(Guid conversationId) =>
            new("Invite.AlreadyPending", $"A pending invite already exists for conversation '{conversationId}'.",
                new Dictionary<string, object> { ["conversationId"] = conversationId }, DomainErrorKind.Conflict);

        public static Error SelfInvite() =>
            new("Invite.SelfInvite", "A player cannot invite themselves.", kind: DomainErrorKind.Validation);
    }
}

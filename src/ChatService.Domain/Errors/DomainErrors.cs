using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Domain.Errors;

public static class DomainErrors
{
    public static class Conversation
    {
        public static Error NotFound(Guid conversationId) =>
            new("Conversation.NotFound", $"Conversation '{conversationId}' was not found.",
                new Dictionary<string, object> { ["conversationId"] = conversationId });

        public static Error NotParticipant(Guid conversationId, Guid playerId) =>
            new("Conversation.NotParticipant", $"Player '{playerId}' is not a participant of conversation '{conversationId}'.",
                new Dictionary<string, object> { ["conversationId"] = conversationId, ["playerId"] = playerId });

        public static Error SelfConversation() =>
            new("Conversation.SelfConversation", "A player cannot start a conversation with themselves.");
    }

    public static class Message
    {
        public static Error BodyEmpty() =>
            new("Message.BodyEmpty", "Message body cannot be empty.");

        public static Error BodyTooLong(int length) =>
            new("Message.BodyTooLong", $"Message body is too long ({length} chars, max 2000).",
                new Dictionary<string, object> { ["length"] = length, ["maxLength"] = 2000 });
    }

    public static class Invite
    {
        public static Error NotFound(Guid inviteId) =>
            new("Invite.NotFound", $"Invite '{inviteId}' was not found.",
                new Dictionary<string, object> { ["inviteId"] = inviteId });

        public static Error NotPending(Guid inviteId) =>
            new("Invite.NotPending", $"Invite '{inviteId}' is not in Pending status.",
                new Dictionary<string, object> { ["inviteId"] = inviteId });

        public static Error NotInvitee(Guid inviteId) =>
            new("Invite.NotInvitee", $"Player is not the invitee of invite '{inviteId}'.",
                new Dictionary<string, object> { ["inviteId"] = inviteId });

        public static Error NotInviter(Guid inviteId) =>
            new("Invite.NotInviter", $"Player is not the inviter of invite '{inviteId}'.",
                new Dictionary<string, object> { ["inviteId"] = inviteId });

        public static Error Expired(Guid inviteId) =>
            new("Invite.Expired", $"Invite '{inviteId}' has expired.",
                new Dictionary<string, object> { ["inviteId"] = inviteId });

        public static Error AlreadyPending(Guid conversationId) =>
            new("Invite.AlreadyPending", $"A pending invite already exists for conversation '{conversationId}'.",
                new Dictionary<string, object> { ["conversationId"] = conversationId });

        public static Error SelfInvite() =>
            new("Invite.SelfInvite", "A player cannot invite themselves.");
    }
}

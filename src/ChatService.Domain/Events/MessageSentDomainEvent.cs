using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when a player sends a message in a conversation.
/// Mapped to <c>chat-service.message-sent</c> by the infrastructure mapper.
/// </summary>
public sealed record MessageSentDomainEvent(
    Guid ConversationId,
    Guid MessageId,
    Guid SenderId,
    Guid RecipientId,
    string BodyPreview,
    DateTime SentAtUtc) : IDomainEvent;

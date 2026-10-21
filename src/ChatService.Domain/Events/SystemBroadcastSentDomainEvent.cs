using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when an admin sends a system broadcast to a conversation.
/// Mapped to <c>chat-service.system-broadcast-sent</c> by the infrastructure mapper.
/// </summary>
public sealed record SystemBroadcastSentDomainEvent(
    Guid ConversationId,
    Guid MessageId,
    string BodyPreview,
    Guid IssuedByAdminId) : IDomainEvent;

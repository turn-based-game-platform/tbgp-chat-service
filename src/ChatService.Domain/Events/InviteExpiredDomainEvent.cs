using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when an invite expires (lazy expiration enforced on Accept).
/// Mapped to <c>chat-service.invite-expired</c> by the infrastructure mapper.
/// </summary>
public sealed record InviteExpiredDomainEvent(
    Guid InviteId,
    Guid ConversationId,
    Guid InviterId,
    Guid InviteeId) : IDomainEvent;

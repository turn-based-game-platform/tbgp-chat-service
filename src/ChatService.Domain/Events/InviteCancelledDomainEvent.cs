using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when the inviter cancels their own pending invite.
/// Mapped to <c>chat-service.invite-cancelled</c> by the infrastructure mapper.
/// </summary>
public sealed record InviteCancelledDomainEvent(
    Guid InviteId,
    Guid ConversationId,
    Guid InviterId,
    Guid InviteeId) : IDomainEvent;

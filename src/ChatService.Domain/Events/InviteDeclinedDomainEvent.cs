using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when the invitee declines an invite.
/// Mapped to <c>chat-service.invite-declined</c> by the infrastructure mapper.
/// </summary>
public sealed record InviteDeclinedDomainEvent(
    Guid InviteId,
    Guid ConversationId,
    Guid InviterId,
    Guid InviteeId) : IDomainEvent;

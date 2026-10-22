using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when a player creates a duel invite.
/// Mapped to <c>chat-service.invite-created</c> by the infrastructure mapper.
/// </summary>
public sealed record InviteCreatedDomainEvent(
    Guid InviteId,
    Guid ConversationId,
    Guid InviterId,
    Guid InviteeId,
    DateTime ExpiresAtUtc) : IDomainEvent;

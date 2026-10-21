using Platform.Shared.Kernel.Domain;

namespace TurnBasedGame.ChatService.Domain.Events;

/// <summary>
/// Raised when the invitee accepts an invite. Triggers GameSession creation.
/// Mapped to <c>chat-service.invite-accepted</c> by the infrastructure mapper.
/// </summary>
public sealed record InviteAcceptedDomainEvent(
    Guid InviteId,
    Guid ConversationId,
    Guid InviterId,
    Guid InviteeId,
    string ProposedConfig) : IDomainEvent;

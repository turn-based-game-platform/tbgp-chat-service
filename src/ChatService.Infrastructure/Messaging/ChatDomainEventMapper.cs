using Platform.Shared.Contracts;
using Platform.Shared.Contracts.ChatService;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Kernel.Domain;
using TurnBasedGame.ChatService.Domain.Events;

namespace TurnBasedGame.ChatService.Infrastructure.Messaging;

/// <summary>
/// Maps chat domain events to their integration event shapes.
/// The envelope (EventId, OccurredAtUtc, TraceId, CorrelationId) is filled by the
/// <see cref="DomainEventDispatcherInterceptor"/>, not here.
/// </summary>
public sealed class ChatDomainEventMapper : IDomainEventMapper
{
    public IntegrationEvent? Map(IDomainEvent domainEvent) => domainEvent switch
    {
        MessageSentDomainEvent e => new MessageSentEvent
        {
            ConversationId = e.ConversationId,
            MessageId = e.MessageId,
            SenderId = e.SenderId,
            RecipientId = e.RecipientId,
            BodyPreview = e.BodyPreview,
            SentAtUtc = e.SentAtUtc
        },
        InviteCreatedDomainEvent e => new InviteCreatedEvent
        {
            InviteId = e.InviteId,
            ConversationId = e.ConversationId,
            InviterId = e.InviterId,
            InviteeId = e.InviteeId,
            ExpiresAtUtc = e.ExpiresAtUtc
        },
        InviteAcceptedDomainEvent e => new InviteAcceptedEvent
        {
            InviteId = e.InviteId,
            ConversationId = e.ConversationId,
            InviterId = e.InviterId,
            InviteeId = e.InviteeId,
            ProposedConfig = e.ProposedConfig
        },
        InviteDeclinedDomainEvent e => new InviteDeclinedEvent
        {
            InviteId = e.InviteId,
            ConversationId = e.ConversationId,
            InviterId = e.InviterId,
            InviteeId = e.InviteeId
        },
        InviteCancelledDomainEvent e => new InviteCancelledEvent
        {
            InviteId = e.InviteId,
            ConversationId = e.ConversationId,
            InviterId = e.InviterId,
            InviteeId = e.InviteeId
        },
        InviteExpiredDomainEvent e => new InviteExpiredEvent
        {
            InviteId = e.InviteId,
            ConversationId = e.ConversationId,
            InviterId = e.InviterId,
            InviteeId = e.InviteeId
        },
        SystemBroadcastSentDomainEvent e => new SystemBroadcastSentEvent
        {
            ConversationId = e.ConversationId,
            MessageId = e.MessageId,
            BodyPreview = e.BodyPreview,
            IssuedByAdminId = e.IssuedByAdminId
        },
        _ => null
    };
}

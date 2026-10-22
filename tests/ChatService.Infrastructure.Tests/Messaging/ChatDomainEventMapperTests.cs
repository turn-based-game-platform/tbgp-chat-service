using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Contracts.ChatService;
using TurnBasedGame.ChatService.Domain.Events;
using TurnBasedGame.ChatService.Infrastructure.Messaging;

namespace TurnBasedGame.ChatService.Infrastructure.Tests.Messaging;

/// <summary>
/// Verifies every domain event maps to the correct integration event shape. This is the
/// cross-service contract: a broken mapping silently corrupts the events consumed by
/// game-service and notification-service.
/// </summary>
[TestFixture]
public sealed class ChatDomainEventMapperTests
{
    private readonly ChatDomainEventMapper _mapper = new();

    [Test]
    public void MessageSent_ShouldMapToMessageSentEvent()
    {
        var conversationId = Guid.CreateVersion7();
        var messageId = Guid.CreateVersion7();
        var senderId = Guid.CreateVersion7();
        var recipientId = Guid.CreateVersion7();
        var sentAt = DateTime.UtcNow;

        var result = _mapper.Map(new MessageSentDomainEvent(
            conversationId, messageId, senderId, recipientId, "Hello!", sentAt));

        result.Should().BeOfType<MessageSentEvent>();
        var evt = (MessageSentEvent)result!;
        evt.ConversationId.Should().Be(conversationId);
        evt.MessageId.Should().Be(messageId);
        evt.SenderId.Should().Be(senderId);
        evt.RecipientId.Should().Be(recipientId);
        evt.BodyPreview.Should().Be("Hello!");
        evt.SentAtUtc.Should().Be(sentAt);
    }

    [Test]
    public void InviteCreated_ShouldMapToInviteCreatedEvent()
    {
        var inviteId = Guid.CreateVersion7();
        var conversationId = Guid.CreateVersion7();
        var inviterId = Guid.CreateVersion7();
        var inviteeId = Guid.CreateVersion7();
        var expiresAt = DateTime.UtcNow.AddMinutes(5);

        var result = _mapper.Map(new InviteCreatedDomainEvent(
            inviteId, conversationId, inviterId, inviteeId, expiresAt));

        result.Should().BeOfType<InviteCreatedEvent>();
        var evt = (InviteCreatedEvent)result!;
        evt.InviteId.Should().Be(inviteId);
        evt.ConversationId.Should().Be(conversationId);
        evt.InviterId.Should().Be(inviterId);
        evt.InviteeId.Should().Be(inviteeId);
        evt.ExpiresAtUtc.Should().Be(expiresAt);
    }

    [Test]
    public void InviteAccepted_ShouldMapToInviteAcceptedEvent()
    {
        var inviteId = Guid.CreateVersion7();
        var conversationId = Guid.CreateVersion7();
        var inviterId = Guid.CreateVersion7();
        var inviteeId = Guid.CreateVersion7();

        var result = _mapper.Map(new InviteAcceptedDomainEvent(
            inviteId, conversationId, inviterId, inviteeId, "{\"game\":\"tictactoe\"}"));

        result.Should().BeOfType<InviteAcceptedEvent>();
        var evt = (InviteAcceptedEvent)result!;
        evt.InviteId.Should().Be(inviteId);
        evt.ConversationId.Should().Be(conversationId);
        evt.InviterId.Should().Be(inviterId);
        evt.InviteeId.Should().Be(inviteeId);
        evt.ProposedConfig.Should().Be("{\"game\":\"tictactoe\"}");
    }

    [Test]
    public void InviteDeclined_ShouldMapToInviteDeclinedEvent()
    {
        var inviteId = Guid.CreateVersion7();
        var conversationId = Guid.CreateVersion7();
        var inviterId = Guid.CreateVersion7();
        var inviteeId = Guid.CreateVersion7();

        var result = _mapper.Map(new InviteDeclinedDomainEvent(
            inviteId, conversationId, inviterId, inviteeId));

        result.Should().BeOfType<InviteDeclinedEvent>();
        var evt = (InviteDeclinedEvent)result!;
        evt.InviteId.Should().Be(inviteId);
        evt.InviterId.Should().Be(inviterId);
        evt.InviteeId.Should().Be(inviteeId);
    }

    [Test]
    public void InviteCancelled_ShouldMapToInviteCancelledEvent()
    {
        var inviteId = Guid.CreateVersion7();
        var conversationId = Guid.CreateVersion7();
        var inviterId = Guid.CreateVersion7();
        var inviteeId = Guid.CreateVersion7();

        var result = _mapper.Map(new InviteCancelledDomainEvent(
            inviteId, conversationId, inviterId, inviteeId));

        result.Should().BeOfType<InviteCancelledEvent>();
        var evt = (InviteCancelledEvent)result!;
        evt.InviteId.Should().Be(inviteId);
        evt.InviterId.Should().Be(inviterId);
        evt.InviteeId.Should().Be(inviteeId);
    }

    [Test]
    public void InviteExpired_ShouldMapToInviteExpiredEvent()
    {
        var inviteId = Guid.CreateVersion7();
        var conversationId = Guid.CreateVersion7();
        var inviterId = Guid.CreateVersion7();
        var inviteeId = Guid.CreateVersion7();

        var result = _mapper.Map(new InviteExpiredDomainEvent(
            inviteId, conversationId, inviterId, inviteeId));

        result.Should().BeOfType<InviteExpiredEvent>();
        var evt = (InviteExpiredEvent)result!;
        evt.InviteId.Should().Be(inviteId);
        evt.InviterId.Should().Be(inviterId);
        evt.InviteeId.Should().Be(inviteeId);
    }

    [Test]
    public void SystemBroadcastSent_ShouldMapToSystemBroadcastSentEvent()
    {
        var conversationId = Guid.CreateVersion7();
        var messageId = Guid.CreateVersion7();
        var adminId = Guid.CreateVersion7();

        var result = _mapper.Map(new SystemBroadcastSentDomainEvent(
            conversationId, messageId, "Broadcast!", adminId));

        result.Should().BeOfType<SystemBroadcastSentEvent>();
        var evt = (SystemBroadcastSentEvent)result!;
        evt.ConversationId.Should().Be(conversationId);
        evt.MessageId.Should().Be(messageId);
        evt.BodyPreview.Should().Be("Broadcast!");
        evt.IssuedByAdminId.Should().Be(adminId);
    }
}

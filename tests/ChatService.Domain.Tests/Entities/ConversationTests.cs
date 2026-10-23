using FluentAssertions;
using NUnit.Framework;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Events;

namespace TurnBasedGame.ChatService.Domain.Tests.Entities;

[TestFixture]
public sealed class ConversationTests
{
    [Test]
    public void Create_ShouldSetParticipants()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var conversation = Conversation.Create(alice, bob);

        conversation.ParticipantAId.Should().Be(alice);
        conversation.ParticipantBId.Should().Be(bob);
        conversation.Messages.Should().BeEmpty();
    }

    [Test]
    public void HasParticipant_ShouldReturnTrueForBothParticipants()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob);

        conversation.HasParticipant(alice).Should().BeTrue();
        conversation.HasParticipant(bob).Should().BeTrue();
        conversation.HasParticipant(Guid.CreateVersion7()).Should().BeFalse();
    }

    [Test]
    public void GetOtherParticipant_ShouldReturnTheOtherSide()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob);

        conversation.GetOtherParticipant(alice).Should().Be(bob);
        conversation.GetOtherParticipant(bob).Should().Be(alice);
        conversation.GetOtherParticipant(Guid.CreateVersion7()).Should().BeNull();
    }

    [Test]
    public void SendMessage_ShouldAddMessage_AndRaiseMessageSentEvent()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob);

        var message = conversation.SendMessage(alice, "Hello Bob!");

        conversation.Messages.Should().ContainSingle();
        message.SenderId.Should().Be(alice);
        message.Body.Should().Be("Hello Bob!");
        conversation.DomainEvents.Should().ContainSingle(e => e is MessageSentDomainEvent);
    }

    [Test]
    public void SendMessage_ShouldTruncateLongBody()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob);

        var longBody = new string('x', 200);
        var message = conversation.SendMessage(alice, longBody);

        message.Body.Should().Be(longBody);
        var evt = conversation.DomainEvents.OfType<MessageSentDomainEvent>().Single();
        evt.BodyPreview.Should().HaveLength(120);
    }

    [Test]
    public void SendSystemMessage_ShouldHaveNullSender()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob);

        var message = conversation.SendSystemMessage("System announcement");

        message.SenderId.Should().BeNull();
        conversation.Messages.Should().ContainSingle();
    }

    [Test]
    public void DeleteMessage_BySender_ShouldSoftDeleteTheMessage()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7());
        var message = conversation.SendMessage(alice, "to be deleted");

        var result = conversation.DeleteMessage(message.Id, alice);

        result.IsSuccess.Should().BeTrue();
        message.IsDeleted.Should().BeTrue();
        message.DeletedAtUtc.Should().NotBeNull();
    }

    [Test]
    public void DeleteMessage_ByNonSender_ShouldReturnNotSender_AndKeepMessage()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob);
        var message = conversation.SendMessage(alice, "alice's message");

        var result = conversation.DeleteMessage(message.Id, bob);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Message.NotSenderCode);
        message.IsDeleted.Should().BeFalse();
    }

    [Test]
    public void DeleteMessage_SystemMessage_CannotBeDeletedByPlayer()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7());
        var system = conversation.SendSystemMessage("system notice");

        var result = conversation.DeleteMessage(system.Id, alice);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Message.NotSenderCode);
    }

    [Test]
    public void DeleteMessage_UnknownMessage_ShouldReturnNotFound()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7());

        var result = conversation.DeleteMessage(Guid.CreateVersion7(), alice);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Message.NotFoundCode);
    }

    [Test]
    public void DeleteMessage_AlreadyDeleted_ShouldBeIdempotent()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7());
        var message = conversation.SendMessage(alice, "msg");
        conversation.DeleteMessage(message.Id, alice);

        var result = conversation.DeleteMessage(message.Id, alice);

        result.IsSuccess.Should().BeTrue();
        message.IsDeleted.Should().BeTrue();
    }
}

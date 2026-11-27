using FluentAssertions;
using NUnit.Framework;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Events;

namespace TurnBasedGame.ChatService.Domain.Tests.Entities;

[TestFixture]
public sealed class ConversationTests
{
    private static readonly DateTime Now = new(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Create_ShouldStoreThePairInOneOrder_WhoeverStartsIt()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var byAlice = Conversation.Create(alice, bob, Now);
        var byBob = Conversation.Create(bob, alice, Now);

        (byAlice.ParticipantAId, byAlice.ParticipantBId).Should().Be((byBob.ParticipantAId, byBob.ParticipantBId));
        (byAlice.ParticipantAId, byAlice.ParticipantBId).Should().Be(Conversation.OrderPair(bob, alice));
        byAlice.HasParticipant(alice).Should().BeTrue();
        byAlice.HasParticipant(bob).Should().BeTrue();
        byAlice.Messages.Should().BeEmpty();
    }

    [Test]
    public void HasParticipant_ShouldReturnTrueForBothParticipants()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob, Now);

        conversation.HasParticipant(alice).Should().BeTrue();
        conversation.HasParticipant(bob).Should().BeTrue();
        conversation.HasParticipant(Guid.CreateVersion7()).Should().BeFalse();
    }

    [Test]
    public void GetOtherParticipant_ShouldReturnTheOtherSide()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob, Now);

        conversation.GetOtherParticipant(alice).Should().Be(bob);
        conversation.GetOtherParticipant(bob).Should().Be(alice);
        conversation.GetOtherParticipant(Guid.CreateVersion7()).Should().BeNull();
    }

    [Test]
    public void SendMessage_ShouldAddMessage_AndRaiseMessageSentEvent()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob, Now);

        var message = conversation.SendMessage(alice, "Hello Bob!", Now);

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
        var conversation = Conversation.Create(alice, bob, Now);

        var longBody = new string('x', 200);
        var message = conversation.SendMessage(alice, longBody, Now);

        message.Body.Should().Be(longBody);
        var evt = conversation.DomainEvents.OfType<MessageSentDomainEvent>().Single();
        evt.BodyPreview.Should().HaveLength(120);
    }

    [Test]
    public void SendMessage_ShouldNotCutThePreviewInsideACharacter()
    {
        // The 120th UTF-16 unit is the first half of the emoji (a surrogate pair): cut there, the preview would end in
        // half a character, which no JSON writer accepts.
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), Now);

        conversation.SendMessage(alice, new string('a', 119) + "😀 and more", Now);

        conversation.DomainEvents.OfType<MessageSentDomainEvent>().Single().BodyPreview
            .Should().Be(new string('a', 119));
    }

    [Test]
    public void SendMessage_ShouldNotCutThePreviewInsideAGrapheme()
    {
        // A thumbs-up with a skin tone is two characters (four UTF-16 units) the reader sees as one: the preview keeps
        // it whole or not at all, never the bare thumbs-up.
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), Now);

        conversation.SendMessage(alice, new string('a', 118) + "👍🏽 and more", Now);

        conversation.DomainEvents.OfType<MessageSentDomainEvent>().Single().BodyPreview
            .Should().Be(new string('a', 118));
    }

    [Test]
    public void SendSystemMessage_ShouldHaveNullSender()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob, Now);

        var message = conversation.SendSystemMessage("System announcement", Now);

        message.SenderId.Should().BeNull();
        conversation.Messages.Should().ContainSingle();
    }

    [Test]
    public void DeleteMessage_BySender_ShouldSoftDeleteTheMessage()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), Now);
        var message = conversation.SendMessage(alice, "to be deleted", Now);

        var result = conversation.DeleteMessage(message.Id, alice, Now);

        result.IsSuccess.Should().BeTrue();
        message.IsDeleted.Should().BeTrue();
        message.DeletedAtUtc.Should().Be(Now);
    }

    [Test]
    public void DeleteMessage_ByNonSender_ShouldReturnNotSender_AndKeepMessage()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob, Now);
        var message = conversation.SendMessage(alice, "alice's message", Now);

        var result = conversation.DeleteMessage(message.Id, bob, Now);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Message.NotSenderCode);
        message.IsDeleted.Should().BeFalse();
    }

    [Test]
    public void DeleteMessage_SystemMessage_CannotBeDeletedByPlayer()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), Now);
        var system = conversation.SendSystemMessage("system notice", Now);

        var result = conversation.DeleteMessage(system.Id, alice, Now);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Message.NotSenderCode);
    }

    [Test]
    public void DeleteMessage_UnknownMessage_ShouldReturnNotFound()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), Now);

        var result = conversation.DeleteMessage(Guid.CreateVersion7(), alice, Now);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Message.NotFoundCode);
    }

    [Test]
    public void DeleteMessage_AlreadyDeleted_ShouldBeIdempotent()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), Now);
        var message = conversation.SendMessage(alice, "msg", Now);
        conversation.DeleteMessage(message.Id, alice, Now);

        var result = conversation.DeleteMessage(message.Id, alice, Now);

        result.IsSuccess.Should().BeTrue();
        message.IsDeleted.Should().BeTrue();
    }
}

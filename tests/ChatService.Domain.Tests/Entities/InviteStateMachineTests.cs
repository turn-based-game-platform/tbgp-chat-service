using FluentAssertions;
using NUnit.Framework;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Domain.Tests.Entities;

[TestFixture]
public sealed class InviteStateMachineTests
{
    private static readonly Guid ConversationId = Guid.CreateVersion7();
    private static readonly Guid InviterId = Guid.CreateVersion7();
    private static readonly Guid InviteeId = Guid.CreateVersion7();

    [Test]
    public void Create_ShouldBePending()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        invite.Status.Should().Be(InviteStatus.Pending);
        invite.ExpiresAtUtc.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(5), TimeSpan.FromSeconds(1));
    }

    [Test]
    public void Accept_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        var result = invite.Accept(InviteeId);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Accepted);
    }

    [Test]
    public void Accept_NotInvitee_ShouldFail()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        var result = invite.Accept(Guid.CreateVersion7());

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.NotInvitee");
    }

    [Test]
    public void Accept_NotPending_ShouldFail()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);
        invite.Accept(InviteeId);

        var result = invite.Accept(InviteeId);

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.NotPending");
    }

    [Test]
    public void Decline_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        var result = invite.Decline(InviteeId);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Declined);
    }

    [Test]
    public void Cancel_ByInviter_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        var result = invite.Cancel(InviterId);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Cancelled);
    }

    [Test]
    public void Cancel_NotInviter_ShouldFail()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        var result = invite.Cancel(InviteeId);

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.NotInviter");
    }

    [Test]
    public void Expire_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId);

        var result = invite.Expire();

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Expired);
    }
}

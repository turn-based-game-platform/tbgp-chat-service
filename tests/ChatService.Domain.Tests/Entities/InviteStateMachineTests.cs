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
    private static readonly DateTime Now = new(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Test]
    public void Create_ShouldBePending_ForItsLifetimeFromNow()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        invite.Status.Should().Be(InviteStatus.Pending);
        invite.ExpiresAtUtc.Should().Be(Now + Invite.Lifetime);
    }

    [Test]
    public void Accept_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Accept(InviteeId, Now);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Accepted);
        invite.RespondedAtUtc.Should().Be(Now);
    }

    [Test]
    public void Accept_AtItsDeadline_ShouldFailAsExpired()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Accept(InviteeId, Now + Invite.Lifetime);

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.Expired");
        invite.Status.Should().Be(InviteStatus.Pending);
    }

    [Test]
    public void Accept_ByTheInviter_ShouldFailAsNotTheInvitee()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Accept(InviterId, Now);

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.NotInvitee");
    }

    [Test]
    public void AStranger_ShouldFindNoInvite_WhateverItsState()
    {
        var stranger = Guid.CreateVersion7();
        var pending = Invite.Create(ConversationId, InviterId, InviteeId, Now);
        var accepted = Invite.Create(ConversationId, InviterId, InviteeId, Now);
        accepted.Accept(InviteeId, Now);

        var answers = new[]
        {
            pending.Accept(stranger, Now), pending.Decline(stranger, Now), pending.Cancel(stranger, Now),
            accepted.Accept(stranger, Now), accepted.Decline(stranger, Now), accepted.Cancel(stranger, Now),
        };

        answers.Should().OnlyContain(r => !r.IsSuccess && r.Errors[0].Code == "Invite.NotFound");
        pending.Status.Should().Be(InviteStatus.Pending);
    }

    [Test]
    public void Accept_NotPending_ShouldFail()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);
        invite.Accept(InviteeId, Now);

        var result = invite.Accept(InviteeId, Now);

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.NotPending");
    }

    [Test]
    public void Decline_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Decline(InviteeId, Now);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Declined);
    }

    [Test]
    public void Cancel_ByInviter_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Cancel(InviterId, Now);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Cancelled);
    }

    [Test]
    public void Cancel_NotInviter_ShouldFail()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Cancel(InviteeId, Now);

        result.IsSuccess.Should().BeFalse();
        result.Errors[0].Code.Should().Be("Invite.NotInviter");
    }

    [Test]
    public void Expire_ShouldTransition()
    {
        var invite = Invite.Create(ConversationId, InviterId, InviteeId, Now);

        var result = invite.Expire(Now + Invite.Lifetime);

        result.IsSuccess.Should().BeTrue();
        invite.Status.Should().Be(InviteStatus.Expired);
        invite.History.Last().TransitionedAtUtc.Should().Be(Now + Invite.Lifetime);
    }
}

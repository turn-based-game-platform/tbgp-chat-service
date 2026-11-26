using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Events;

namespace TurnBasedGame.ChatService.Domain.Entities;

public sealed class Invite : AggregateRoot<Guid>, IStatefulEntity, IAuditable
{
    private readonly List<InviteStatusHistory> _history = [];

    public Guid ConversationId { get; private set; }
    public Guid InviterId { get; private set; }
    public Guid InviteeId { get; private set; }
    public InviteStatus Status { get; private set; } = InviteStatus.Pending;
    public string ProposedConfig { get; private set; } = "{}";
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? RespondedAtUtc { get; private set; }

    // IAuditable
    DateTime IAuditable.CreatedAtUtc { get => CreatedAtUtc; set => CreatedAtUtc = value; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public IReadOnlyCollection<InviteStatusHistory> History => _history.AsReadOnly();

    /// <summary>
    /// Whether the invite's time is up at <paramref name="nowUtc"/>. Expiry is lazy: an expired invite stays
    /// <see cref="InviteStatus.Pending"/> until something touches it — it can no longer be accepted, and a new invite
    /// closes it (<see cref="Expire"/>).
    /// </summary>
    public bool HasExpiredAt(DateTime nowUtc) => ExpiresAtUtc <= nowUtc;

    private Invite() { }

    private Invite(Guid id, Guid conversationId, Guid inviterId, Guid inviteeId, DateTime createdAtUtc) : base(id)
    {
        ConversationId = conversationId;
        InviterId = inviterId;
        InviteeId = inviteeId;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = createdAtUtc.Add(Lifetime);
        _history.Add(InviteStatusHistory.Record(id, null, InviteStatus.Pending, null, createdAtUtc));

        AddDomainEvent(new InviteCreatedDomainEvent(id, conversationId, inviterId, inviteeId, ExpiresAtUtc));
    }

    /// <summary>How long an invite stays open: a rule of the game's start, not a setting.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    public static Invite Create(Guid conversationId, Guid inviterId, Guid inviteeId, DateTime createdAtUtc)
    {
        return new Invite(GuidV7.NewGuid(), conversationId, inviterId, inviteeId, createdAtUtc);
    }

    /// <summary>Whether the player is the invite's inviter or invitee; to anyone else the invite does not exist.</summary>
    public bool IsParticipant(Guid playerId) => playerId == InviterId || playerId == InviteeId;

    public Result Accept(Guid byPlayerId, DateTime nowUtc)
    {
        if (!IsParticipant(byPlayerId))
        {
            return DomainErrors.Invite.NotFound(Id);
        }

        if (Status != InviteStatus.Pending)
        {
            return DomainErrors.Invite.NotPending(Id);
        }

        if (byPlayerId != InviteeId)
        {
            return DomainErrors.Invite.NotInvitee(Id);
        }

        if (HasExpiredAt(nowUtc))
        {
            return DomainErrors.Invite.Expired(Id);
        }

        Transition(InviteStatus.Accepted, byPlayerId, nowUtc);
        AddDomainEvent(new InviteAcceptedDomainEvent(Id, ConversationId, InviterId, InviteeId, ProposedConfig));
        return Result.Success();
    }

    public Result Decline(Guid byPlayerId, DateTime nowUtc)
    {
        if (!IsParticipant(byPlayerId))
        {
            return DomainErrors.Invite.NotFound(Id);
        }

        if (Status != InviteStatus.Pending)
        {
            return DomainErrors.Invite.NotPending(Id);
        }

        if (byPlayerId != InviteeId)
        {
            return DomainErrors.Invite.NotInvitee(Id);
        }

        Transition(InviteStatus.Declined, byPlayerId, nowUtc);
        AddDomainEvent(new InviteDeclinedDomainEvent(Id, ConversationId, InviterId, InviteeId));
        return Result.Success();
    }

    public Result Cancel(Guid byPlayerId, DateTime nowUtc)
    {
        if (!IsParticipant(byPlayerId))
        {
            return DomainErrors.Invite.NotFound(Id);
        }

        if (Status != InviteStatus.Pending)
        {
            return DomainErrors.Invite.NotPending(Id);
        }

        if (byPlayerId != InviterId)
        {
            return DomainErrors.Invite.NotInviter(Id);
        }

        Transition(InviteStatus.Cancelled, byPlayerId, nowUtc);
        AddDomainEvent(new InviteCancelledDomainEvent(Id, ConversationId, InviterId, InviteeId));
        return Result.Success();
    }

    public Result Expire(DateTime nowUtc)
    {
        if (Status != InviteStatus.Pending)
        {
            return DomainErrors.Invite.NotPending(Id);
        }

        Transition(InviteStatus.Expired, null, nowUtc);
        AddDomainEvent(new InviteExpiredDomainEvent(Id, ConversationId, InviterId, InviteeId));
        return Result.Success();
    }

    private void Transition(InviteStatus toStatus, Guid? byPlayerId, DateTime nowUtc)
    {
        var fromStatus = Status;
        Status = toStatus;
        RespondedAtUtc = nowUtc;
        _history.Add(InviteStatusHistory.Record(Id, fromStatus, toStatus, byPlayerId, nowUtc));
    }
}

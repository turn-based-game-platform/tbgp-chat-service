using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;

namespace TurnBasedGame.ChatService.Domain.Entities;

public sealed class Invite : AggregateRoot<Guid>, IStatefulEntity, IAuditable
{
    private readonly List<InviteStatusHistory> _history = [];

    public Guid ConversationId { get; private set; }
    public Guid InviterId { get; private set; }
    public Guid InviteeId { get; private set; }
    public InviteStatus Status { get; private set; } = InviteStatus.Pending;
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? RespondedAtUtc { get; private set; }

    // IAuditable
    DateTime IAuditable.CreatedAtUtc { get => CreatedAtUtc; set => CreatedAtUtc = value; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public IReadOnlyCollection<InviteStatusHistory> History => _history.AsReadOnly();

    private Invite() { }

    private Invite(Guid id, Guid conversationId, Guid inviterId, Guid inviteeId) : base(id)
    {
        ConversationId = conversationId;
        InviterId = inviterId;
        InviteeId = inviteeId;
        CreatedAtUtc = DateTime.UtcNow;
        ExpiresAtUtc = CreatedAtUtc.AddMinutes(5);
        _history.Add(InviteStatusHistory.Record(id, null, InviteStatus.Pending, null));
    }

    public static Invite Create(Guid conversationId, Guid inviterId, Guid inviteeId)
    {
        return new Invite(GuidV7.NewGuid(), conversationId, inviterId, inviteeId);
    }

    public Result Accept(Guid byPlayerId)
    {
        if (Status != InviteStatus.Pending)
            return DomainErrors.Invite.NotPending(Id);
        if (byPlayerId != InviteeId)
            return DomainErrors.Invite.NotInvitee(Id);

        return Transition(InviteStatus.Accepted, byPlayerId);
    }

    public Result Decline(Guid byPlayerId)
    {
        if (Status != InviteStatus.Pending)
            return DomainErrors.Invite.NotPending(Id);
        if (byPlayerId != InviteeId)
            return DomainErrors.Invite.NotInvitee(Id);

        return Transition(InviteStatus.Declined, byPlayerId);
    }

    public Result Cancel(Guid byPlayerId)
    {
        if (Status != InviteStatus.Pending)
            return DomainErrors.Invite.NotPending(Id);
        if (byPlayerId != InviterId)
            return DomainErrors.Invite.NotInviter(Id);

        return Transition(InviteStatus.Cancelled, byPlayerId);
    }

    public Result Expire()
    {
        if (Status != InviteStatus.Pending)
            return DomainErrors.Invite.NotPending(Id);

        return Transition(InviteStatus.Expired, null);
    }

    private Result Transition(InviteStatus toStatus, Guid? byPlayerId)
    {
        var fromStatus = Status;
        Status = toStatus;
        RespondedAtUtc = DateTime.UtcNow;
        _history.Add(InviteStatusHistory.Record(Id, fromStatus, toStatus, byPlayerId));
        return Result.Success();
    }
}
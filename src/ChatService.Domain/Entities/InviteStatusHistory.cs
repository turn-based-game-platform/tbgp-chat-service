using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Domain.Entities;

public sealed class InviteStatusHistory : Entity<Guid>
{
    public Guid InviteId { get; private set; }
    public InviteStatus? FromStatus { get; private set; }
    public InviteStatus ToStatus { get; private set; }
    public DateTime TransitionedAtUtc { get; private set; }
    public Guid? TransitionedBy { get; private set; }

    private InviteStatusHistory() { }

    private InviteStatusHistory(
        Guid id, Guid inviteId, InviteStatus? fromStatus, InviteStatus toStatus, Guid? transitionedBy, DateTime transitionedAtUtc)
        : base(id)
    {
        InviteId = inviteId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        TransitionedAtUtc = transitionedAtUtc;
        TransitionedBy = transitionedBy;
    }

    public static InviteStatusHistory Record(
        Guid inviteId, InviteStatus? fromStatus, InviteStatus toStatus, Guid? transitionedBy, DateTime transitionedAtUtc)
    {
        return new InviteStatusHistory(GuidV7.NewGuid(), inviteId, fromStatus, toStatus, transitionedBy, transitionedAtUtc);
    }
}

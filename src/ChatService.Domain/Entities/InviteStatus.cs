namespace TurnBasedGame.ChatService.Domain.Entities;

/// <summary>
/// Where an invite stands: <c>Pending</c> — waiting for the invitee; <c>Accepted</c> — the invitee accepted, and the game is made from it;
/// <c>Declined</c> — the invitee refused; <c>Cancelled</c> — the inviter withdrew it; <c>Expired</c> — it ran out, closed
/// when the next invite of its conversation came.
/// </summary>
public enum InviteStatus
{
    Pending,
    Accepted,
    Declined,
    Cancelled,
    Expired
}

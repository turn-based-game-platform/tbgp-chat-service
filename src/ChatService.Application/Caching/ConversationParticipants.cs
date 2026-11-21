namespace TurnBasedGame.ChatService.Application.Caching;

/// <summary>
/// Cached, immutable participant pair of a 1:1 conversation — the minimum needed to
/// authorize a message read without loading the whole aggregate (and its messages).
/// </summary>
public sealed record ConversationParticipants(Guid ParticipantAId, Guid ParticipantBId)
{
    public bool HasParticipant(Guid playerId) => ParticipantAId == playerId || ParticipantBId == playerId;
}

using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Application.Dto;

/// <summary>A conversation of two players.</summary>
public sealed record ConversationDto
{
    /// <summary>The conversation's id.</summary>
    public required Guid Id { get; init; }

    /// <summary>One of its two players — the one whose id sorts first.</summary>
    public required Guid ParticipantAId { get; init; }

    /// <summary>The other player.</summary>
    public required Guid ParticipantBId { get; init; }

    /// <summary>When it began, in UTC.</summary>
    public required DateTime CreatedAtUtc { get; init; }

    public static ConversationDto FromEntity(Conversation entity) => new()
    {
        Id = entity.Id,
        ParticipantAId = entity.ParticipantAId,
        ParticipantBId = entity.ParticipantBId,
        CreatedAtUtc = entity.CreatedAtUtc
    };
}

/// <summary>A message of a conversation.</summary>
public sealed record MessageDto
{
    /// <summary>The message's id.</summary>
    public required Guid Id { get; init; }

    /// <summary>The conversation it belongs to.</summary>
    public required Guid ConversationId { get; init; }

    /// <summary>The player who sent it; null for the platform's own, an admin's broadcast.</summary>
    public required Guid? SenderId { get; init; }

    /// <summary>Its text, as sent.</summary>
    public required string Body { get; init; }

    /// <summary>When it was sent, in UTC.</summary>
    public required DateTime SentAtUtc { get; init; }

    /// <summary>
    /// Whether its sender deleted it: only an admin's reading shows a deleted message, so to a player this is always
    /// false.
    /// </summary>
    public required bool IsDeleted { get; init; }

    public static MessageDto FromEntity(Message entity) => new()
    {
        Id = entity.Id,
        ConversationId = entity.ConversationId,
        SenderId = entity.SenderId,
        Body = entity.Body,
        SentAtUtc = entity.SentAtUtc,
        IsDeleted = entity.IsDeleted
    };
}

/// <summary>An invite to a game, from one player of a conversation to the other.</summary>
public sealed record InviteDto
{
    /// <summary>The invite's id.</summary>
    public required Guid Id { get; init; }

    /// <summary>The conversation it was made in.</summary>
    public required Guid ConversationId { get; init; }

    /// <summary>The player who invited.</summary>
    public required Guid InviterId { get; init; }

    /// <summary>The player invited.</summary>
    public required Guid InviteeId { get; init; }

    /// <summary>Where the invite stands.</summary>
    public required InviteStatus Status { get; init; }

    /// <summary>
    /// When it runs out, in UTC: past it, the invite can no longer be accepted, though it reads as pending until something
    /// closes it.
    /// </summary>
    public required DateTime ExpiresAtUtc { get; init; }

    /// <summary>When it was made, in UTC.</summary>
    public required DateTime CreatedAtUtc { get; init; }

    /// <summary>When it stopped pending — accepted, declined, cancelled or closed as expired — in UTC; null while pending.</summary>
    public required DateTime? RespondedAtUtc { get; init; }

    public static InviteDto FromEntity(Invite entity) => new()
    {
        Id = entity.Id,
        ConversationId = entity.ConversationId,
        InviterId = entity.InviterId,
        InviteeId = entity.InviteeId,
        Status = entity.Status,
        ExpiresAtUtc = entity.ExpiresAtUtc,
        CreatedAtUtc = entity.CreatedAtUtc,
        RespondedAtUtc = entity.RespondedAtUtc
    };
}

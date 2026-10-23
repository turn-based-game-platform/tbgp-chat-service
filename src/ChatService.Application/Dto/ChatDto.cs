using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Application.Dto;

public sealed record ConversationDto
{
    public Guid Id { get; init; }
    public Guid ParticipantAId { get; init; }
    public Guid ParticipantBId { get; init; }
    public DateTime CreatedAtUtc { get; init; }

    public static ConversationDto FromEntity(Conversation entity) => new()
    {
        Id = entity.Id,
        ParticipantAId = entity.ParticipantAId,
        ParticipantBId = entity.ParticipantBId,
        CreatedAtUtc = entity.CreatedAtUtc
    };
}

public sealed record MessageDto
{
    public Guid Id { get; init; }
    public Guid ConversationId { get; init; }
    public Guid? SenderId { get; init; }
    public string Body { get; init; } = null!;
    public DateTime SentAtUtc { get; init; }

    /// <summary>
    /// True only on the admin monitoring path (which bypasses the soft-delete query filter).
    /// On player-facing reads deleted messages are hidden entirely, so this is always false there.
    /// </summary>
    public bool IsDeleted { get; init; }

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

public sealed record InviteDto
{
    public Guid Id { get; init; }
    public Guid ConversationId { get; init; }
    public Guid InviterId { get; init; }
    public Guid InviteeId { get; init; }
    public string Status { get; init; } = null!;
    public DateTime ExpiresAtUtc { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? RespondedAtUtc { get; init; }

    public static InviteDto FromEntity(Invite entity) => new()
    {
        Id = entity.Id,
        ConversationId = entity.ConversationId,
        InviterId = entity.InviterId,
        InviteeId = entity.InviteeId,
        Status = entity.Status.ToString(),
        ExpiresAtUtc = entity.ExpiresAtUtc,
        CreatedAtUtc = entity.CreatedAtUtc,
        RespondedAtUtc = entity.RespondedAtUtc
    };
}

using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Domain.Entities;

public sealed class Message : Entity<Guid>, ISoftDeletable
{
    /// <summary>The longest body a message — a player's or an admin's broadcast — may have, in UTF-16 units.</summary>
    public const int MaxBodyLength = 2000;

    public Guid ConversationId { get; private set; }
    public Guid? SenderId { get; private set; }
    public string Body { get; private set; } = null!;
    public DateTime SentAtUtc { get; private set; }

    // ISoftDeletable — set by MarkDeleted() (and, generically, by the platform
    // SoftDeleteInterceptor); a global query filter hides deleted messages on read.
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    private Message() { }

    private Message(Guid id, Guid conversationId, Guid? senderId, string body, DateTime sentAtUtc) : base(id)
    {
        ConversationId = conversationId;
        SenderId = senderId;
        Body = body;
        SentAtUtc = sentAtUtc;
    }

    public static Message Create(Guid conversationId, Guid? senderId, string body, DateTime sentAtUtc)
    {
        return new Message(GuidV7.NewGuid(), conversationId, senderId, body, sentAtUtc);
    }

    /// <summary>Soft-deletes the message (idempotent). The global query filter then hides it.</summary>
    public void MarkDeleted(DateTime deletedAtUtc)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAtUtc = deletedAtUtc;
    }
}

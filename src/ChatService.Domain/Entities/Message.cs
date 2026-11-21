using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Domain.Entities;

public sealed class Message : Entity<Guid>, ISoftDeletable
{
    public Guid ConversationId { get; private set; }
    public Guid? SenderId { get; private set; }
    public string Body { get; private set; } = null!;
    public DateTime SentAtUtc { get; private set; }

    // ISoftDeletable — set by MarkDeleted() (and, generically, by the platform
    // SoftDeleteInterceptor); a global query filter hides deleted messages on read.
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    private Message() { }

    private Message(Guid id, Guid conversationId, Guid? senderId, string body) : base(id)
    {
        ConversationId = conversationId;
        SenderId = senderId;
        Body = body;
        SentAtUtc = DateTime.UtcNow;
    }

    public static Message Create(Guid conversationId, Guid? senderId, string body)
    {
        return new Message(GuidV7.NewGuid(), conversationId, senderId, body);
    }

    /// <summary>Soft-deletes the message (idempotent). The global query filter then hides it.</summary>
    public void MarkDeleted()
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAtUtc = DateTime.UtcNow;
    }
}

using System.Globalization;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Events;

namespace TurnBasedGame.ChatService.Domain.Entities;

public sealed class Conversation : AggregateRoot<Guid>, IAuditable
{
    private readonly List<Message> _messages = [];

    public Guid ParticipantAId { get; private set; }
    public Guid ParticipantBId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // IAuditable
    DateTime IAuditable.CreatedAtUtc { get => CreatedAtUtc; set => CreatedAtUtc = value; }
    public string? CreatedBy { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string? UpdatedBy { get; set; }

    public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

    private Conversation() { }

    private Conversation(Guid id, Guid participantAId, Guid participantBId, DateTime createdAtUtc) : base(id)
    {
        ParticipantAId = participantAId;
        ParticipantBId = participantBId;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>
    /// A conversation of two. Its seats are symmetric, so the pair is stored in one order (<see cref="OrderPair"/>):
    /// the unique index on it then holds one conversation per pair, whichever player started it.
    /// </summary>
    public static Conversation Create(Guid participantAId, Guid participantBId, DateTime createdAtUtc)
    {
        var (first, second) = OrderPair(participantAId, participantBId);
        return new Conversation(GuidV7.NewGuid(), first, second, createdAtUtc);
    }

    /// <summary>The pair in the order a conversation stores it — the smaller id first; the lookup by pair uses it too.</summary>
    public static (Guid First, Guid Second) OrderPair(Guid playerAId, Guid playerBId) =>
        playerAId.CompareTo(playerBId) <= 0 ? (playerAId, playerBId) : (playerBId, playerAId);

    public bool HasParticipant(Guid playerId)
    {
        return ParticipantAId == playerId || ParticipantBId == playerId;
    }

    public Guid? GetOtherParticipant(Guid playerId)
    {
        if (ParticipantAId == playerId)
        {
            return ParticipantBId;
        }

        if (ParticipantBId == playerId)
        {
            return ParticipantAId;
        }

        return null;
    }

    public Message SendMessage(Guid? senderId, string body, DateTime sentAtUtc)
    {
        var message = Message.Create(Id, senderId, body, sentAtUtc);
        _messages.Add(message);

        if (senderId is not null)
        {
            var recipientId = GetOtherParticipant(senderId.Value);
            if (recipientId is not null)
            {
                AddDomainEvent(new MessageSentDomainEvent(
                    Id, message.Id, senderId.Value, recipientId.Value,
                    Truncate(body), message.SentAtUtc));
            }
        }

        return message;
    }

    /// <summary>
    /// Soft-deletes a message in this conversation. Only its sender may delete it
    /// (system messages, <c>SenderId == null</c>, are never deletable this way).
    /// Idempotent: deleting an already-deleted message succeeds as a no-op. The caller
    /// must load the conversation with the target message included.
    /// </summary>
    public Result DeleteMessage(Guid messageId, Guid requesterId, DateTime deletedAtUtc)
    {
        var message = _messages.SingleOrDefault(m => m.Id == messageId);
        if (message is null)
        {
            return DomainErrors.Message.NotFound(messageId);
        }

        if (message.SenderId != requesterId)
        {
            return DomainErrors.Message.NotSender(messageId);
        }

        message.MarkDeleted(deletedAtUtc);
        return Result.Success();
    }

    public Message SendSystemMessage(string body, DateTime sentAtUtc, Guid? issuedByAdminId = null)
    {
        var message = Message.Create(Id, null, body, sentAtUtc);
        _messages.Add(message);

        if (issuedByAdminId is not null)
        {
            AddDomainEvent(new SystemBroadcastSentDomainEvent(
                Id, message.Id, Truncate(body), issuedByAdminId.Value));
        }

        return message;
    }

    /// <summary>
    /// The start of a message for an event's preview: at most <paramref name="maxLength"/> UTF-16 units, cut between
    /// two graphemes — a cut inside a surrogate pair leaves half a character (a reader shows "�"), and a cut inside a
    /// grapheme splits what the reader sees as one sign (an emoji from its skin tone).
    /// </summary>
    private static string Truncate(string body, int maxLength = 120)
    {
        if (body.Length <= maxLength)
        {
            return body;
        }

        var end = 0;
        while (end < body.Length)
        {
            var next = StringInfo.GetNextTextElementLength(body, end);
            if (end + next > maxLength)
            {
                break;
            }

            end += next;
        }

        return body[..end];
    }
}

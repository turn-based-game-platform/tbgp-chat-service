using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Domain;
using Platform.Shared.Kernel.Primitives;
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

    private Conversation(Guid id, Guid participantAId, Guid participantBId) : base(id)
    {
        ParticipantAId = participantAId;
        ParticipantBId = participantBId;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static Conversation Create(Guid participantAId, Guid participantBId)
    {
        return new Conversation(GuidV7.NewGuid(), participantAId, participantBId);
    }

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

    public Message SendMessage(Guid? senderId, string body)
    {
        var message = Message.Create(Id, senderId, body);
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

    public Message SendSystemMessage(string body, Guid? issuedByAdminId = null)
    {
        var message = Message.Create(Id, null, body);
        _messages.Add(message);

        if (issuedByAdminId is not null)
        {
            AddDomainEvent(new SystemBroadcastSentDomainEvent(
                Id, message.Id, Truncate(body), issuedByAdminId.Value));
        }

        return message;
    }

    private static string Truncate(string body, int maxLength = 120)
    {
        return body.Length <= maxLength ? body : body[..maxLength];
    }
}

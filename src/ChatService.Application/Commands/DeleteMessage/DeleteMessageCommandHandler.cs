using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.DeleteMessage;

public sealed class DeleteMessageCommandHandler(IConversationRepository conversationRepo, TimeProvider clock)
    : IRequestHandler<DeleteMessageCommand, Result>
{
    public async Task<Result> Handle(DeleteMessageCommand cmd, CancellationToken ct)
    {
        var conversation = await conversationRepo.GetWithMessageAsync(cmd.ConversationId, cmd.MessageId, ct);
        if (conversation is null)
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        // Not a participant → treat as not found (404) so we never leak other players' chats.
        if (!conversation.HasParticipant(cmd.RequesterId))
        {
            return DomainErrors.Conversation.NotParticipant(cmd.ConversationId, cmd.RequesterId);
        }

        return conversation.DeleteMessage(cmd.MessageId, cmd.RequesterId, clock.GetUtcNow().UtcDateTime);
    }
}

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
        // Missing, or not the requester's: one answer, so we never leak other players' chats.
        var conversation = await conversationRepo.GetWithMessageAsync(cmd.ConversationId, cmd.MessageId, ct);
        if (conversation is null || !conversation.HasParticipant(cmd.RequesterId))
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        return conversation.DeleteMessage(cmd.MessageId, cmd.RequesterId, clock.GetUtcNow().UtcDateTime);
    }
}

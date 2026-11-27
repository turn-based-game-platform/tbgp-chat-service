using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.SendMessage;

public sealed class SendMessageCommandHandler(IConversationRepository conversationRepo, TimeProvider clock)
    : IRequestHandler<SendMessageCommand, Result>
{
    public async Task<Result> Handle(SendMessageCommand cmd, CancellationToken ct)
    {
        // Missing, or not the sender's: one answer.
        var conversation = await conversationRepo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null || !conversation.HasParticipant(cmd.SenderId))
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        conversation.SendMessage(cmd.SenderId, cmd.Body, clock.GetUtcNow().UtcDateTime);
        return Result.Success();
    }
}

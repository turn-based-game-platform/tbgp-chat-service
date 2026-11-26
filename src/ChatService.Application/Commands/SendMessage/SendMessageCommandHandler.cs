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
        var conversation = await conversationRepo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null)
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        if (!conversation.HasParticipant(cmd.SenderId))
        {
            return DomainErrors.Conversation.NotParticipant(cmd.ConversationId, cmd.SenderId);
        }

        conversation.SendMessage(cmd.SenderId, cmd.Body, clock.GetUtcNow().UtcDateTime);
        return Result.Success();
    }
}

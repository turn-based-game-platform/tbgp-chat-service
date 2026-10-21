using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.AdminBroadcast;

public sealed class AdminBroadcastCommandHandler(IConversationRepository conversationRepo)
    : IRequestHandler<AdminBroadcastCommand, Result>
{
    public async Task<Result> Handle(AdminBroadcastCommand cmd, CancellationToken ct)
    {
        var conversation = await conversationRepo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null)
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        conversation.SendSystemMessage(cmd.Body, cmd.AdminId);
        return Result.Success();
    }
}

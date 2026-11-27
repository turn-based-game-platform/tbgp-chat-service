using MediatR;
using Microsoft.Extensions.Logging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Logging;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.AdminBroadcast;

public sealed class AdminBroadcastCommandHandler(
    IConversationRepository conversationRepo,
    TimeProvider clock,
    ILogger<AdminBroadcastCommandHandler> logger)
    : IRequestHandler<AdminBroadcastCommand, Result>
{
    public async Task<Result> Handle(AdminBroadcastCommand cmd, CancellationToken ct)
    {
        var conversation = await conversationRepo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null)
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        conversation.SendSystemMessage(cmd.Body, clock.GetUtcNow().UtcDateTime, cmd.AdminId);
        ChatLog.AdminBroadcastSent(logger, conversation.Id);
        return Result.Success();
    }
}

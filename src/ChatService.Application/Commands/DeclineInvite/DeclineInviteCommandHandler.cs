using MediatR;
using Microsoft.Extensions.Logging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Logging;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.DeclineInvite;

public sealed class DeclineInviteCommandHandler(
    IInviteRepository inviteRepo, TimeProvider clock, ILogger<DeclineInviteCommandHandler> logger)
    : IRequestHandler<DeclineInviteCommand, Result>
{
    public async Task<Result> Handle(DeclineInviteCommand cmd, CancellationToken ct)
    {
        var invite = await inviteRepo.GetByIdAsync(cmd.InviteId, ct);
        if (invite is null)
        {
            return DomainErrors.Invite.NotFound(cmd.InviteId);
        }

        var result = invite.Decline(cmd.PlayerId, clock.GetUtcNow().UtcDateTime);
        if (result.IsSuccess)
        {
            ChatLog.InviteDeclined(logger, invite.Id, invite.ConversationId);
        }

        return result;
    }
}

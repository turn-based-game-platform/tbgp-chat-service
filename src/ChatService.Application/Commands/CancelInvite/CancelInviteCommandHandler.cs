using MediatR;
using Microsoft.Extensions.Logging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Logging;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.CancelInvite;

public sealed class CancelInviteCommandHandler(
    IInviteRepository inviteRepo, TimeProvider clock, ILogger<CancelInviteCommandHandler> logger)
    : IRequestHandler<CancelInviteCommand, Result>
{
    public async Task<Result> Handle(CancelInviteCommand cmd, CancellationToken ct)
    {
        var invite = await inviteRepo.GetByIdAsync(cmd.InviteId, ct);
        if (invite is null)
        {
            return DomainErrors.Invite.NotFound(cmd.InviteId);
        }

        var result = invite.Cancel(cmd.PlayerId, clock.GetUtcNow().UtcDateTime);
        if (result.IsSuccess)
        {
            ChatLog.InviteCancelled(logger, invite.Id, invite.ConversationId);
        }

        return result;
    }
}

using MediatR;
using Microsoft.Extensions.Logging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Logging;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.AcceptInvite;

public sealed class AcceptInviteCommandHandler(
    IInviteRepository inviteRepo, TimeProvider clock, ILogger<AcceptInviteCommandHandler> logger)
    : IRequestHandler<AcceptInviteCommand, Result>
{
    public async Task<Result> Handle(AcceptInviteCommand cmd, CancellationToken ct)
    {
        var invite = await inviteRepo.GetByIdAsync(cmd.InviteId, ct);
        if (invite is null)
        {
            return DomainErrors.Invite.NotFound(cmd.InviteId);
        }

        var result = invite.Accept(cmd.PlayerId, clock.GetUtcNow().UtcDateTime);
        if (result.IsSuccess)
        {
            ChatLog.InviteAccepted(logger, invite.Id, invite.ConversationId);
        }

        return result;
    }
}

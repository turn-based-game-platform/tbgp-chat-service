using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.DeclineInvite;

public sealed class DeclineInviteCommandHandler(IInviteRepository inviteRepo)
    : IRequestHandler<DeclineInviteCommand, Result>
{
    public async Task<Result> Handle(DeclineInviteCommand cmd, CancellationToken ct)
    {
        var invite = await inviteRepo.GetByIdAsync(cmd.InviteId, ct);
        if (invite is null)
        {
            return DomainErrors.Invite.NotFound(cmd.InviteId);
        }

        return invite.Decline(cmd.PlayerId);
    }
}

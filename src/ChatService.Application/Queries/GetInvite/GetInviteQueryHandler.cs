using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetInvite;

public sealed class GetInviteQueryHandler(IInviteRepository inviteRepo)
    : IRequestHandler<GetInviteQuery, Result<InviteDto>>
{
    public async Task<Result<InviteDto>> Handle(GetInviteQuery query, CancellationToken ct)
    {
        var invite = await inviteRepo.GetByIdAsync(query.InviteId, ct);

        // Only the invite's participants (inviter or invitee) may read it; to anyone else it does not exist.
        if (invite is null
            || (invite.InviterId != query.RequestingPlayerId && invite.InviteeId != query.RequestingPlayerId))
        {
            return DomainErrors.Invite.NotFound(query.InviteId);
        }

        return Result<InviteDto>.Success(InviteDto.FromEntity(invite));
    }
}

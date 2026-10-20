using MediatR;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetInvite;

public sealed class GetInviteQueryHandler(IInviteRepository inviteRepo)
    : IRequestHandler<GetInviteQuery, InviteDto?>
{
    public async Task<InviteDto?> Handle(GetInviteQuery query, CancellationToken ct)
    {
        var invite = await inviteRepo.GetByIdAsync(query.InviteId, ct);

        // Only the invite's participants (inviter or invitee) may read it (spec §2.2).
        if (invite is null
            || (invite.InviterId != query.RequestingPlayerId && invite.InviteeId != query.RequestingPlayerId))
        {
            return null;
        }

        return InviteDto.FromEntity(invite);
    }
}

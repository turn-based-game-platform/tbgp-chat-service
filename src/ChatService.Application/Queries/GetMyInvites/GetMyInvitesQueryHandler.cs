using MediatR;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetMyInvites;

public sealed class GetMyInvitesQueryHandler(IInviteRepository inviteRepo)
    : IRequestHandler<GetMyInvitesQuery, List<InviteDto>>
{
    public async Task<List<InviteDto>> Handle(GetMyInvitesQuery query, CancellationToken ct)
    {
        var invites = await inviteRepo.GetActiveByPlayerIdAsync(query.PlayerId, ChatLists.MyInvitesLimit, ct);
        return invites.Select(InviteDto.FromEntity).ToList();
    }
}

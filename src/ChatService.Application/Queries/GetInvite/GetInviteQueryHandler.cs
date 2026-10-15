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
        return invite is null ? null : InviteDto.FromEntity(invite);
    }
}
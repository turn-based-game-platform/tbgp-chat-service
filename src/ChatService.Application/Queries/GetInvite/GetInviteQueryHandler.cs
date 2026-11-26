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

        if (invite is null || !invite.IsParticipant(query.RequestingPlayerId))
        {
            return DomainErrors.Invite.NotFound(query.InviteId);
        }

        return Result<InviteDto>.Success(InviteDto.FromEntity(invite));
    }
}

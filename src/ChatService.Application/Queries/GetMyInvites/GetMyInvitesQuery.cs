using MediatR;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetMyInvites;

public sealed record GetMyInvitesQuery(Guid PlayerId) : IRequest<List<InviteDto>>;

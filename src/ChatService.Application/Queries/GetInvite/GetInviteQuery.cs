using MediatR;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetInvite;

public sealed record GetInviteQuery(Guid InviteId, Guid RequestingPlayerId) : IRequest<InviteDto?>;

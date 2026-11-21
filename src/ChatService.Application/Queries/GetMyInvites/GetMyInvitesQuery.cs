using MediatR;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetMyInvites;

/// <summary>A player's active invites, sent and received — pending and before their deadline, the newest first.</summary>
public sealed record GetMyInvitesQuery(Guid PlayerId) : IRequest<List<InviteDto>>;

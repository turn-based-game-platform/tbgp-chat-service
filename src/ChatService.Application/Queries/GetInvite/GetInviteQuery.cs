using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetInvite;

/// <summary>An invite as its inviter or invitee sees it; <c>Invite.NotFound</c> to anyone else.</summary>
public sealed record GetInviteQuery(Guid InviteId, Guid RequestingPlayerId) : IRequest<Result<InviteDto>>;

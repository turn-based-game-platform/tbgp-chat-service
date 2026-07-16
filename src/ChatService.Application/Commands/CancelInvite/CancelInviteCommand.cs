using MediatR;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.CancelInvite;

public sealed record CancelInviteCommand(Guid InviteId, Guid PlayerId) : IRequest<Result>;
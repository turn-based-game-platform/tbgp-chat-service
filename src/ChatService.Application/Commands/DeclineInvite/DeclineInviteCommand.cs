using MediatR;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.DeclineInvite;

public sealed record DeclineInviteCommand(Guid InviteId, Guid PlayerId) : IRequest<Result>;
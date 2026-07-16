using MediatR;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.AcceptInvite;

public sealed record AcceptInviteCommand(Guid InviteId, Guid PlayerId) : IRequest<Result>;
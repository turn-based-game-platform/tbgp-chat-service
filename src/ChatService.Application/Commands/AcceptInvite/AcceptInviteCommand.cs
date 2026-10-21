using MediatR;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.AcceptInvite;

public sealed record AcceptInviteCommand(Guid InviteId, Guid PlayerId) : IRequest<Result>, ICommand<Result>;

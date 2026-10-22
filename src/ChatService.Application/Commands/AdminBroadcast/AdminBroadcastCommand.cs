using MediatR;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.AdminBroadcast;

public sealed record AdminBroadcastCommand(Guid ConversationId, Guid AdminId, string Body) : IRequest<Result>, ICommand<Result>;

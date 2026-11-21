using MediatR;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.SendMessage;

public sealed record SendMessageCommand(Guid ConversationId, Guid SenderId, string Body) : IRequest<Result>, ICommand<Result>;

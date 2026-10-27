using MediatR;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.DeleteMessage;

public sealed record DeleteMessageCommand(Guid ConversationId, Guid MessageId, Guid RequesterId)
    : IRequest<Result>, ICommand<Result>;

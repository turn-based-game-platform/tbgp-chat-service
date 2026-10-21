using MediatR;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.StartConversation;

/// <summary>
/// Starts (or returns) a 1:1 conversation between the current player and another
/// player. Get-or-create semantics: if a conversation between the two already exists,
/// it is returned unchanged.
/// </summary>
public sealed record StartConversationCommand(Guid InitiatorId, Guid OtherPlayerId)
    : IRequest<Result<Guid>>, ICommand<Result<Guid>>;

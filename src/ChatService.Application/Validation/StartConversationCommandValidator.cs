using FluentValidation;
using TurnBasedGame.ChatService.Application.Commands.StartConversation;

namespace TurnBasedGame.ChatService.Application.Validation;

public sealed class StartConversationCommandValidator : AbstractValidator<StartConversationCommand>
{
    public StartConversationCommandValidator()
    {
        RuleFor(x => x.InitiatorId).NotEmpty();
        RuleFor(x => x.OtherPlayerId).NotEmpty();
        RuleFor(x => x.OtherPlayerId).NotEqual(x => x.InitiatorId)
            .WithMessage("A player cannot start a conversation with themselves.");
    }
}

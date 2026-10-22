using FluentValidation;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;

namespace TurnBasedGame.ChatService.Application.Validation;

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Message body cannot be empty.")
            .MaximumLength(2000).WithMessage("Message body must not exceed 2000 characters.");
    }
}

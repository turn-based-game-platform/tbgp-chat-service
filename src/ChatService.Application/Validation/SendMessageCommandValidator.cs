using FluentValidation;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Application.Validation;

public sealed class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Message body cannot be empty.")
            .MaximumLength(Message.MaxBodyLength).WithMessage($"Message body must not exceed {Message.MaxBodyLength} characters.");
    }
}

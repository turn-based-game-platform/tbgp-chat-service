using FluentValidation;
using TurnBasedGame.ChatService.Application.Commands.AdminBroadcast;

namespace TurnBasedGame.ChatService.Application.Validation;

public sealed class AdminBroadcastCommandValidator : AbstractValidator<AdminBroadcastCommand>
{
    public AdminBroadcastCommandValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Broadcast body cannot be empty.")
            .MaximumLength(2000).WithMessage("Broadcast body must not exceed 2000 characters.");
    }
}

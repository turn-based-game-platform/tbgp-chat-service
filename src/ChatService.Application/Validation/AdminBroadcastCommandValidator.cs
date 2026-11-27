using FluentValidation;
using TurnBasedGame.ChatService.Application.Commands.AdminBroadcast;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Application.Validation;

public sealed class AdminBroadcastCommandValidator : AbstractValidator<AdminBroadcastCommand>
{
    public AdminBroadcastCommandValidator()
    {
        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Broadcast body cannot be empty.")
            .MaximumLength(Message.MaxBodyLength).WithMessage($"Broadcast body must not exceed {Message.MaxBodyLength} characters.");
    }
}

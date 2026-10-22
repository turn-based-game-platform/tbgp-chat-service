using FluentValidation;
using TurnBasedGame.ChatService.Application.Commands.CreateInvite;

namespace TurnBasedGame.ChatService.Application.Validation;

public sealed class CreateInviteCommandValidator : AbstractValidator<CreateInviteCommand>
{
    public CreateInviteCommandValidator()
    {
        RuleFor(x => x.ConversationId).NotEmpty();
        RuleFor(x => x.InviterId).NotEmpty();
        RuleFor(x => x.InviteeId).NotEmpty();
        RuleFor(x => x.InviteeId).NotEqual(x => x.InviterId)
            .WithMessage("A player cannot invite themselves.");
    }
}

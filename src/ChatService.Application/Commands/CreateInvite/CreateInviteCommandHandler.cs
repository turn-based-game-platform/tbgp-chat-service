using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.CreateInvite;

public sealed class CreateInviteCommandHandler(
    IConversationRepository conversationRepo,
    IInviteRepository inviteRepo)
    : IRequestHandler<CreateInviteCommand, Result>
{
    public async Task<Result> Handle(CreateInviteCommand cmd, CancellationToken ct)
    {
        var conversation = await conversationRepo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null)
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);

        if (!conversation.HasParticipant(cmd.InviterId))
            return DomainErrors.Conversation.NotParticipant(cmd.ConversationId, cmd.InviterId);

        if (!conversation.HasParticipant(cmd.InviteeId))
            return DomainErrors.Conversation.NotParticipant(cmd.ConversationId, cmd.InviteeId);

        var pendingInvite = await inviteRepo.GetPendingByConversationAsync(cmd.ConversationId, ct);
        if (pendingInvite is not null)
            return DomainErrors.Invite.AlreadyPending(cmd.ConversationId);

        var invite = Invite.Create(cmd.ConversationId, cmd.InviterId, cmd.InviteeId);
        await inviteRepo.AddAsync(invite, ct);
        return Result.Success();
    }
}
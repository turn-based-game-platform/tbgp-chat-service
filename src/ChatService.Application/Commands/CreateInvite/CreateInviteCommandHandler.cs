using MediatR;
using Microsoft.Extensions.Logging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Logging;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.CreateInvite;

public sealed class CreateInviteCommandHandler(
    IConversationRepository conversationRepo,
    IInviteRepository inviteRepo,
    TimeProvider clock,
    ILogger<CreateInviteCommandHandler> logger)
    : IRequestHandler<CreateInviteCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateInviteCommand cmd, CancellationToken ct)
    {
        if (cmd.InviterId == cmd.InviteeId)
        {
            return DomainErrors.Invite.SelfInvite();
        }

        var conversation = await conversationRepo.GetByIdAsync(cmd.ConversationId, ct);
        if (conversation is null)
        {
            return DomainErrors.Conversation.NotFound(cmd.ConversationId);
        }

        if (!conversation.HasParticipant(cmd.InviterId))
        {
            return DomainErrors.Conversation.NotParticipant(cmd.ConversationId, cmd.InviterId);
        }

        if (!conversation.HasParticipant(cmd.InviteeId))
        {
            return DomainErrors.Conversation.NotParticipant(cmd.ConversationId, cmd.InviteeId);
        }

        // One pending invite per conversation. Two invites at once would both find none: the lock makes the second
        // wait for the first and find it; the partial unique index stays the guarantee.
        await inviteRepo.LockInvitesAsync(cmd.ConversationId, ct);

        var now = clock.GetUtcNow().UtcDateTime;
        var pendingInvite = await inviteRepo.GetPendingByConversationAsync(cmd.ConversationId, ct);
        if (pendingInvite is not null)
        {
            if (!pendingInvite.HasExpiredAt(now))
            {
                return DomainErrors.Invite.AlreadyPending(cmd.ConversationId);
            }

            // Expiry is lazy, so an expired invite is still pending until something touches it: closed here (its
            // expiry goes out as an event), it gives way to the new one in the same transaction.
            pendingInvite.Expire(now);
            ChatLog.InviteExpired(logger, pendingInvite.Id, pendingInvite.ConversationId);
        }

        var invite = Invite.Create(cmd.ConversationId, cmd.InviterId, cmd.InviteeId, now);
        await inviteRepo.AddAsync(invite, ct);
        ChatLog.InviteCreated(logger, invite.Id, invite.ConversationId, invite.InviteeId);
        return Result<Guid>.Success(invite.Id);
    }
}

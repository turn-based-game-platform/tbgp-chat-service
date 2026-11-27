using MediatR;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Commands.StartConversation;

public sealed class StartConversationCommandHandler(IConversationRepository conversationRepo, TimeProvider clock)
    : IRequestHandler<StartConversationCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(StartConversationCommand cmd, CancellationToken ct)
    {
        if (cmd.InitiatorId == cmd.OtherPlayerId)
        {
            return DomainErrors.Conversation.SelfConversation();
        }

        // Find or create: two starts for one pair at once would both find nothing and both insert. The lock makes the
        // second wait for the first and find its conversation; the pair's unique index stays the guarantee.
        await conversationRepo.LockPairAsync(cmd.InitiatorId, cmd.OtherPlayerId, ct);

        var existing = await conversationRepo.GetByParticipantsAsync(cmd.InitiatorId, cmd.OtherPlayerId, ct);
        if (existing is not null)
        {
            return Result<Guid>.Success(existing.Id);
        }

        var conversation = Conversation.Create(cmd.InitiatorId, cmd.OtherPlayerId, clock.GetUtcNow().UtcDateTime);
        await conversationRepo.AddAsync(conversation, ct);
        return Result<Guid>.Success(conversation.Id);
    }
}

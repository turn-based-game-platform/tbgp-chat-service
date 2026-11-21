using MediatR;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetConversations;

public sealed class GetConversationsQueryHandler(IConversationRepository repository)
    : IRequestHandler<GetConversationsQuery, List<ConversationDto>>
{
    public async Task<List<ConversationDto>> Handle(GetConversationsQuery query, CancellationToken ct)
    {
        var conversations = await repository.GetByParticipantIdAsync(query.PlayerId, ct);
        return conversations.Select(ConversationDto.FromEntity).ToList();
    }
}

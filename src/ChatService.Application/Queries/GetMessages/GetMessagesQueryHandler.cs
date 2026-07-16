using MediatR;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(IMessageRepository repository)
    : IRequestHandler<GetMessagesQuery, (List<MessageDto> Items, int TotalCount)>
{
    public async Task<(List<MessageDto> Items, int TotalCount)> Handle(GetMessagesQuery query, CancellationToken ct)
    {
        var messages = await repository.GetByConversationIdAsync(query.ConversationId, query.Page, query.PageSize, ct);
        var totalCount = await repository.CountByConversationIdAsync(query.ConversationId, ct);
        var dtos = messages.Select(MessageDto.FromEntity).ToList();
        return (dtos, totalCount);
    }
}
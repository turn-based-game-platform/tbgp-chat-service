using MediatR;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;

public sealed class GetAdminConversationMessagesQueryHandler(IMessageRepository repository)
    : IRequestHandler<GetAdminConversationMessagesQuery, (List<MessageDto> Items, int TotalCount)>
{
    public async Task<(List<MessageDto> Items, int TotalCount)> Handle(GetAdminConversationMessagesQuery query, CancellationToken ct)
    {
        // Admin monitoring includes soft-deleted messages (DTO flags them as deleted).
        var messages = await repository.GetByConversationIdIncludingDeletedAsync(query.ConversationId, query.Page, query.PageSize, ct);
        var totalCount = await repository.CountByConversationIdIncludingDeletedAsync(query.ConversationId, ct);
        var dtos = messages.Select(MessageDto.FromEntity).ToList();
        return (dtos, totalCount);
    }
}

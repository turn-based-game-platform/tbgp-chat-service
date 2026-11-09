using MediatR;
using Platform.Shared.Kernel.Paging;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;

public sealed class GetAdminConversationMessagesQueryHandler(IMessageRepository repository)
    : IRequestHandler<GetAdminConversationMessagesQuery, CursorPage<MessageDto>>
{
    public async Task<CursorPage<MessageDto>> Handle(GetAdminConversationMessagesQuery query, CancellationToken ct)
    {
        // Admin monitoring includes soft-deleted messages (DTO flags them as deleted).
        var page = await repository.GetPageIncludingDeletedAsync(query.ConversationId, query.Page, ct);
        return page.Map(MessageDto.FromEntity);
    }
}

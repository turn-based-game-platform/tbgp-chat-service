using MediatR;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;

public sealed class GetAdminConversationMessagesQueryHandler(
    IConversationRepository conversationRepo, IMessageRepository messageRepo)
    : IRequestHandler<GetAdminConversationMessagesQuery, Result<CursorPage<MessageDto>>>
{
    public async Task<Result<CursorPage<MessageDto>>> Handle(GetAdminConversationMessagesQuery query, CancellationToken ct)
    {
        // A conversation that does not exist is a 404 to an admin too, not an empty feed.
        if (await conversationRepo.GetByIdAsync(query.ConversationId, ct) is null)
        {
            return DomainErrors.Conversation.NotFound(query.ConversationId);
        }

        // Admin monitoring includes soft-deleted messages (DTO flags them as deleted).
        var page = await messageRepo.GetPageIncludingDeletedAsync(query.ConversationId, query.Page, ct);
        return Result<CursorPage<MessageDto>>.Success(page.Map(MessageDto.FromEntity));
    }
}

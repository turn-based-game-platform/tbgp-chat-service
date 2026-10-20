using MediatR;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(
    IMessageRepository messageRepo,
    IConversationRepository conversationRepo)
    : IRequestHandler<GetMessagesQuery, (List<MessageDto> Items, int TotalCount)?>
{
    public async Task<(List<MessageDto> Items, int TotalCount)?> Handle(GetMessagesQuery query, CancellationToken ct)
    {
        var conversation = await conversationRepo.GetByIdAsync(query.ConversationId, ct);

        // Not found, or the caller is not a participant → treat as not found (404) so the
        // endpoint does not leak other players' conversations (spec §2.2).
        if (conversation is null || !conversation.HasParticipant(query.RequestingPlayerId))
        {
            return null;
        }

        var messages = await messageRepo.GetByConversationIdAsync(query.ConversationId, query.Page, query.PageSize, ct);
        var totalCount = await messageRepo.CountByConversationIdAsync(query.ConversationId, ct);
        var dtos = messages.Select(MessageDto.FromEntity).ToList();
        return (dtos, totalCount);
    }
}

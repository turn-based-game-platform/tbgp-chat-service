using MediatR;
using Platform.Shared.Caching;
using Platform.Shared.Kernel.Paging;
using TurnBasedGame.ChatService.Application.Caching;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(
    IMessageRepository messageRepo,
    IConversationRepository conversationRepo,
    IPlatformCache cache)
    : IRequestHandler<GetMessagesQuery, CursorPage<MessageDto>?>
{
    public async Task<CursorPage<MessageDto>?> Handle(GetMessagesQuery query, CancellationToken ct)
    {
        // Conversation participants are immutable, so cache them for the authorization check instead of loading the
        // aggregate on every message-page read; a conversation that does not exist is not cached.
        var participants = await cache.GetOrSetAsync<ConversationParticipants?>(
            ConversationCacheKeys.ById(query.ConversationId),
            async token => await conversationRepo.GetByIdAsync(query.ConversationId, token) is { } conversation
                ? new ConversationParticipants(conversation.ParticipantAId, conversation.ParticipantBId)
                : null,
            ConversationCacheKeys.Ttl,
            ct);

        // Not found, or not a participant → null (404), so the endpoint does not leak other players' conversations.
        if (participants is null || !participants.HasParticipant(query.RequestingPlayerId))
        {
            return null;
        }

        var page = await messageRepo.GetPageAsync(query.ConversationId, query.Page, ct);
        return page.Map(MessageDto.FromEntity);
    }
}

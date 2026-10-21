using MediatR;
using Platform.Shared.Caching;
using TurnBasedGame.ChatService.Application.Caching;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(
    IMessageRepository messageRepo,
    IConversationRepository conversationRepo,
    IPlatformCache cache)
    : IRequestHandler<GetMessagesQuery, (List<MessageDto> Items, int TotalCount)?>
{
    public async Task<(List<MessageDto> Items, int TotalCount)?> Handle(GetMessagesQuery query, CancellationToken ct)
    {
        // Conversation participants are immutable, so cache them for the authorization
        // check (spec §2.2) instead of loading the aggregate on every message-page read.
        var key = ConversationCacheKeys.ById(query.ConversationId);
        var participants = await cache.GetAsync<ConversationParticipants>(key, ct);
        if (participants is null)
        {
            var conversation = await conversationRepo.GetByIdAsync(query.ConversationId, ct);
            if (conversation is null)
            {
                return null; // not found → do not cache
            }

            participants = new ConversationParticipants(conversation.ParticipantAId, conversation.ParticipantBId);
            await cache.SetAsync(key, participants, ConversationCacheKeys.Ttl, ct);
        }

        // Not a participant → treat as not found (404) so the endpoint does not leak
        // other players' conversations.
        if (!participants.HasParticipant(query.RequestingPlayerId))
        {
            return null;
        }

        var messages = await messageRepo.GetByConversationIdAsync(query.ConversationId, query.Page, query.PageSize, ct);
        var totalCount = await messageRepo.CountByConversationIdAsync(query.ConversationId, ct);
        var dtos = messages.Select(MessageDto.FromEntity).ToList();
        return (dtos, totalCount);
    }
}

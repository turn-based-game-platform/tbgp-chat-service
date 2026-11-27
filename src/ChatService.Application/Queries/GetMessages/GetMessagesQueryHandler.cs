using MediatR;
using Platform.Shared.Caching;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Caching;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

public sealed class GetMessagesQueryHandler(
    IMessageRepository messageRepo,
    IConversationRepository conversationRepo,
    IPlatformCache cache)
    : IRequestHandler<GetMessagesQuery, Result<CursorPage<MessageDto>>>
{
    public async Task<Result<CursorPage<MessageDto>>> Handle(GetMessagesQuery query, CancellationToken ct)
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

        // Missing, or not the caller's: one answer, so the endpoint does not leak other players' conversations.
        if (participants is null || !participants.HasParticipant(query.RequestingPlayerId))
        {
            return DomainErrors.Conversation.NotFound(query.ConversationId);
        }

        var page = await messageRepo.GetPageAsync(query.ConversationId, query.Page, ct);
        return Result<CursorPage<MessageDto>>.Success(page.Map(MessageDto.FromEntity));
    }
}

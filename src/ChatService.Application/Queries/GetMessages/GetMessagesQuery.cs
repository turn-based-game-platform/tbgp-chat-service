using MediatR;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

/// <summary>A page of a conversation's message feed; <c>Conversation.NotFound</c> when the caller is not a participant.</summary>
public sealed record GetMessagesQuery(Guid ConversationId, Guid RequestingPlayerId, CursorPageRequest Page)
    : IRequest<Result<CursorPage<MessageDto>>>;

using MediatR;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Kernel.Primitives;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;

/// <summary>
/// A page of any conversation's message feed for admin monitoring, deleted messages included and flagged;
/// <c>Conversation.NotFound</c> for a conversation that does not exist.
/// </summary>
public sealed record GetAdminConversationMessagesQuery(Guid ConversationId, CursorPageRequest Page)
    : IRequest<Result<CursorPage<MessageDto>>>;

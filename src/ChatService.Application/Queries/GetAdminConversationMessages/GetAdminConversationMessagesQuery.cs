using MediatR;
using Platform.Shared.Kernel.Paging;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;

/// <summary>A page of any conversation's message feed for admin monitoring, deleted messages included and flagged.</summary>
public sealed record GetAdminConversationMessagesQuery(Guid ConversationId, CursorPageRequest Page) : IRequest<CursorPage<MessageDto>>;

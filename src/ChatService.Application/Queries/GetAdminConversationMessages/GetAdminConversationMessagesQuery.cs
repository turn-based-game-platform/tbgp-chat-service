using MediatR;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;

public sealed record GetAdminConversationMessagesQuery(Guid ConversationId, int Page, int PageSize) : IRequest<(List<MessageDto> Items, int TotalCount)>;

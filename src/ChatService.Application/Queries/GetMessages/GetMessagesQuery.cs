using MediatR;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetMessages;

public sealed record GetMessagesQuery(Guid ConversationId, Guid RequestingPlayerId, int Page, int PageSize)
    : IRequest<(List<MessageDto> Items, int TotalCount)?>;

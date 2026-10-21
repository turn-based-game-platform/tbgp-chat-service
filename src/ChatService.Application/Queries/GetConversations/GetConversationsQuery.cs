using MediatR;
using TurnBasedGame.ChatService.Application.Dto;

namespace TurnBasedGame.ChatService.Application.Queries.GetConversations;

public sealed record GetConversationsQuery(Guid PlayerId) : IRequest<List<ConversationDto>>;

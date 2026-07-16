using MediatR;
using Platform.Shared.Kernel.Primitives;

namespace TurnBasedGame.ChatService.Application.Commands.CreateInvite;

public sealed record CreateInviteCommand(Guid ConversationId, Guid InviterId, Guid InviteeId) : IRequest<Result>;
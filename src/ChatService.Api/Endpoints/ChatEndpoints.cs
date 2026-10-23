using MediatR;
using Microsoft.AspNetCore.Mvc;
using Platform.Shared.Security;
using Platform.Shared.Web;
using TurnBasedGame.ChatService.Application.Commands.AcceptInvite;
using TurnBasedGame.ChatService.Application.Commands.AdminBroadcast;
using TurnBasedGame.ChatService.Application.Commands.CancelInvite;
using TurnBasedGame.ChatService.Application.Commands.CreateInvite;
using TurnBasedGame.ChatService.Application.Commands.DeclineInvite;
using TurnBasedGame.ChatService.Application.Commands.DeleteMessage;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Application.Commands.StartConversation;
using TurnBasedGame.ChatService.Application.Dto;
using TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;
using TurnBasedGame.ChatService.Application.Queries.GetConversations;
using TurnBasedGame.ChatService.Application.Queries.GetInvite;
using TurnBasedGame.ChatService.Application.Queries.GetMessages;
using TurnBasedGame.ChatService.Application.Queries.GetMyInvites;
using TurnBasedGame.ChatService.Domain.Errors;

namespace TurnBasedGame.ChatService.Api.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/conversations").WithTags("Chat");

        group.MapGet("/", GetConversations).RequireAuthorization();
        group.MapPost("/", StartConversation).RequireAuthorization();
        group.MapGet("/{id:guid}/messages", GetMessages).RequireAuthorization();
        group.MapPost("/{id:guid}/messages", SendMessage).RequireAuthorization();
        group.MapDelete("/{id:guid}/messages/{messageId:guid}", DeleteMessage).RequireAuthorization();
        group.MapPost("/{id:guid}/invites", CreateInvite).RequireAuthorization();

        app.MapGet("/invites/mine", GetMyInvites).RequireAuthorization();
        app.MapGet("/invites/{id:guid}", GetInvite).RequireAuthorization();
        app.MapPost("/invites/{id:guid}/accept", AcceptInvite).RequireAuthorization();
        app.MapPost("/invites/{id:guid}/decline", DeclineInvite).RequireAuthorization();
        app.MapPost("/invites/{id:guid}/cancel", CancelInvite).RequireAuthorization();

        app.MapGet("/admin/conversations/{id:guid}/messages", GetAdminMessages).RequireAuthorization("platform.admin");
        app.MapPost("/admin/conversations/{id:guid}/broadcast", AdminBroadcast).RequireAuthorization("platform.admin");

        return app;
    }

    private static async Task<IResult> GetConversations(IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new GetConversationsQuery(userId), ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> StartConversation(
        StartConversationRequest request, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new StartConversationCommand(userId, request.OtherPlayerId), ct);
        return result.IsSuccess
            ? Results.Ok(new { conversationId = result.Value })
            : Results.BadRequest(result.Errors);
    }

    private static async Task<IResult> GetInvite(Guid id, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new GetInviteQuery(id, userId), ct);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    private static async Task<IResult> GetMyInvites(IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new GetMyInvitesQuery(userId), ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetMessages(Guid id, [FromQuery] int page, [FromQuery] int pageSize, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new GetMessagesQuery(id, userId, page, pageSize), ct);
        return result is null
            ? Results.NotFound()
            : Results.Ok(PageResult<MessageDto>.Create(result.Value.Items, result.Value.TotalCount, page, pageSize));
    }

    private static async Task<IResult> SendMessage(Guid id, SendMessageRequest request, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new SendMessageCommand(id, userId, request.Body), ct);
        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Errors);
    }

    private static async Task<IResult> DeleteMessage(Guid id, Guid messageId, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new DeleteMessageCommand(id, messageId, userId), ct);
        if (result.IsSuccess)
        {
            return Results.NoContent();
        }

        // Sender-only violation → 403; everything else (conversation/message not found, not a
        // participant) → 404 so we never reveal other players' conversations.
        return result.Errors[0].Code == DomainErrors.Message.NotSenderCode
            ? Results.Json(result.Errors, statusCode: StatusCodes.Status403Forbidden)
            : Results.NotFound();
    }

    private static async Task<IResult> CreateInvite(Guid id, CreateInviteRequest request, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new CreateInviteCommand(id, userId, request.InviteeId), ct);
        return result.IsSuccess
            ? Results.Ok(new { inviteId = result.Value })
            : Results.BadRequest(result.Errors);
    }

    private static async Task<IResult> AcceptInvite(Guid id, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new AcceptInviteCommand(id, userId), ct);
        return result.IsSuccess ? Results.Ok() : Results.Conflict(result.Errors);
    }

    private static async Task<IResult> DeclineInvite(Guid id, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new DeclineInviteCommand(id, userId), ct);
        return result.IsSuccess ? Results.Ok() : Results.Conflict(result.Errors);
    }

    private static async Task<IResult> CancelInvite(Guid id, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var userId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new CancelInviteCommand(id, userId), ct);
        return result.IsSuccess ? Results.Ok() : Results.Conflict(result.Errors);
    }

    private static async Task<IResult> GetAdminMessages(Guid id, [FromQuery] int page, [FromQuery] int pageSize, IMediator mediator, CancellationToken ct)
    {
        var (items, totalCount) = await mediator.Send(new GetAdminConversationMessagesQuery(id, page, pageSize), ct);
        return Results.Ok(PageResult<MessageDto>.Create(items, totalCount, page, pageSize));
    }

    private static async Task<IResult> AdminBroadcast(Guid id, AdminBroadcastRequest request, IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        if (!Guid.TryParse(userContext.UserId, out var adminId))
        {
            return Results.Unauthorized();
        }

        var result = await mediator.Send(new AdminBroadcastCommand(id, adminId, request.Body), ct);
        return result.IsSuccess ? Results.Ok() : Results.BadRequest(result.Errors);
    }
}

public sealed record SendMessageRequest(string Body);
public sealed record CreateInviteRequest(Guid InviteeId);
public sealed record AdminBroadcastRequest(string Body);
public sealed record StartConversationRequest(Guid OtherPlayerId);

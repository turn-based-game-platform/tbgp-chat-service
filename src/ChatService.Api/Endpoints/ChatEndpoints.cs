using MediatR;
using Microsoft.AspNetCore.Mvc;
using Platform.Shared.Kernel.Paging;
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
using TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;
using TurnBasedGame.ChatService.Application.Queries.GetConversations;
using TurnBasedGame.ChatService.Application.Queries.GetInvite;
using TurnBasedGame.ChatService.Application.Queries.GetMessages;
using TurnBasedGame.ChatService.Application.Queries.GetMyInvites;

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

        app.MapGet("/admin/conversations/{id:guid}/messages", GetAdminMessages).RequireAuthorization(PlatformPolicies.Admin);
        app.MapPost("/admin/conversations/{id:guid}/broadcast", AdminBroadcast).RequireAuthorization(PlatformPolicies.Admin);

        return app;
    }

    private static async Task<IResult> GetConversations(IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        var result = await mediator.Send(new GetConversationsQuery(userContext.RequireUserId()), ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> StartConversation(
        StartConversationRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new StartConversationCommand(userContext.RequireUserId(), request.OtherPlayerId), ct);
        return result.IsSuccess
            ? Results.Ok(new { conversationId = result.Value })
            : result.ToProblem(http);
    }

    private static async Task<IResult> GetInvite(Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new GetInviteQuery(id, userContext.RequireUserId()), ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem(http);
    }

    private static async Task<IResult> GetMyInvites(IMediator mediator, IUserContext userContext, CancellationToken ct)
    {
        var result = await mediator.Send(new GetMyInvitesQuery(userContext.RequireUserId()), ct);
        return Results.Ok(result);
    }

    // A conversation's messages: a cursor feed, newest first — `before` scrolls back, `after` reads what arrived since.
    private static async Task<IResult> GetMessages(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct,
        [FromQuery] int limit = ListLimits.DefaultLimit, [FromQuery] string? before = null, [FromQuery] string? after = null,
        [FromQuery] string? sort = null)
    {
        var query = new GetMessagesQuery(id, userContext.RequireUserId(), new CursorPageRequest(limit, before, after, sort));
        var result = await mediator.Send(query, ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem(http);
    }

    private static async Task<IResult> SendMessage(Guid id, SendMessageRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new SendMessageCommand(id, userContext.RequireUserId(), request.Body), ct);
        return result.IsSuccess ? Results.Ok() : result.ToProblem(http);
    }

    private static async Task<IResult> DeleteMessage(Guid id, Guid messageId, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        // Error kinds carry the semantics: sender-only violation → 403; conversation/message not found
        // or caller not a participant → 404 (we never reveal other players' conversations exist).
        var result = await mediator.Send(new DeleteMessageCommand(id, messageId, userContext.RequireUserId()), ct);
        return result.IsSuccess ? Results.NoContent() : result.ToProblem(http);
    }

    private static async Task<IResult> CreateInvite(Guid id, CreateInviteRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateInviteCommand(id, userContext.RequireUserId(), request.InviteeId), ct);
        return result.IsSuccess
            ? Results.Ok(new { inviteId = result.Value })
            : result.ToProblem(http);
    }

    private static async Task<IResult> AcceptInvite(Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new AcceptInviteCommand(id, userContext.RequireUserId()), ct);
        return result.IsSuccess ? Results.Ok() : result.ToProblem(http);
    }

    private static async Task<IResult> DeclineInvite(Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new DeclineInviteCommand(id, userContext.RequireUserId()), ct);
        return result.IsSuccess ? Results.Ok() : result.ToProblem(http);
    }

    private static async Task<IResult> CancelInvite(Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new CancelInviteCommand(id, userContext.RequireUserId()), ct);
        return result.IsSuccess ? Results.Ok() : result.ToProblem(http);
    }

    // The same feed for admin monitoring, deleted messages included and flagged.
    private static async Task<IResult> GetAdminMessages(
        Guid id, IMediator mediator, HttpContext http, CancellationToken ct,
        [FromQuery] int limit = ListLimits.DefaultLimit, [FromQuery] string? before = null, [FromQuery] string? after = null,
        [FromQuery] string? sort = null)
    {
        var result = await mediator.Send(new GetAdminConversationMessagesQuery(id, new CursorPageRequest(limit, before, after, sort)), ct);
        return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem(http);
    }

    private static async Task<IResult> AdminBroadcast(Guid id, AdminBroadcastRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new AdminBroadcastCommand(id, userContext.RequireUserId(), request.Body), ct);
        return result.IsSuccess ? Results.Ok() : result.ToProblem(http);
    }
}

public sealed record SendMessageRequest(string Body);
public sealed record CreateInviteRequest(Guid InviteeId);
public sealed record AdminBroadcastRequest(string Body);
public sealed record StartConversationRequest(Guid OtherPlayerId);

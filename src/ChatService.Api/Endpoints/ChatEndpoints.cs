using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Kernel.Primitives;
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
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Api.Endpoints;

public static class ChatEndpoints
{
    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        // Each route declares the refusals of its handler and its domain; the platform adds those it gives a route by what
        // it is (a value it binds, a caller it requires, a body it takes, a dependency it reaches).
        var group = app.MapGroup("/conversations").WithTags("Chat");

        group.MapGet("/", GetConversations).RequireAuthorization();
        group.MapPost("/", StartConversation).RequireAuthorization();
        group.MapGet("/{id:guid}/messages", GetMessages).RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("/{id:guid}/messages", SendMessage).RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:guid}/messages/{messageId:guid}", DeleteMessage).RequireAuthorization()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        // An invitee outside the conversation is a 404, as a conversation that is not the caller's is.
        group.MapPost("/{id:guid}/invites", CreateInvite).RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapGet("/invites/mine", GetMyInvites).RequireAuthorization();
        app.MapGet("/invites/{id:guid}", GetInvite).RequireAuthorization()
            .ProducesProblem(StatusCodes.Status404NotFound);
        app.MapPost("/invites/{id:guid}/accept", AcceptInvite).RequireAuthorization().AnswersAnInvite();
        app.MapPost("/invites/{id:guid}/decline", DeclineInvite).RequireAuthorization().AnswersAnInvite();
        app.MapPost("/invites/{id:guid}/cancel", CancelInvite).RequireAuthorization().AnswersAnInvite();

        app.MapGet("/admin/conversations/{id:guid}/messages", GetAdminMessages).RequireAuthorization(PlatformPolicies.Admin)
            .ProducesProblem(StatusCodes.Status404NotFound);
        app.MapPost("/admin/conversations/{id:guid}/broadcast", AdminBroadcast).RequireAuthorization(PlatformPolicies.Admin)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    // An answer to an invite is refused as an invite missing or not the caller's (404), one the other participant answers
    // (403), or one no longer pending — or, to accept, past its time (409).
    private static RouteHandlerBuilder AnswersAnInvite(this RouteHandlerBuilder route) => route
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<Ok<List<ConversationDto>>> GetConversations(IMediator mediator, IUserContext userContext, CancellationToken ct)
        => TypedResults.Ok(await mediator.Send(new GetConversationsQuery(userContext.RequireUserId()), ct));

    private static async Task<Results<Ok<StartedConversation>, ProblemHttpResult>> StartConversation(
        StartConversationRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new StartConversationCommand(userContext.RequireUserId(), request.OtherPlayerId), ct);
        return result.IsSuccess
            ? TypedResults.Ok(new StartedConversation(result.Value))
            : Result<StartedConversation>.Failure(result.Errors).ToResponse(http);
    }

    private static async Task<Results<Ok<InviteDto>, ProblemHttpResult>> GetInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new GetInviteQuery(id, userContext.RequireUserId()), ct)).ToResponse(http);

    private static async Task<Ok<List<InviteDto>>> GetMyInvites(IMediator mediator, IUserContext userContext, CancellationToken ct)
        => TypedResults.Ok(await mediator.Send(new GetMyInvitesQuery(userContext.RequireUserId()), ct));

    // A conversation's messages: a cursor feed, newest first — `before` scrolls back, `after` reads what arrived since.
    private static async Task<Results<Ok<CursorPage<MessageDto>>, ProblemHttpResult>> GetMessages(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct,
        [FromQuery] int limit = ListLimits.DefaultLimit, [FromQuery] string? before = null, [FromQuery] string? after = null,
        [FromQuery] string? sort = null)
    {
        var query = new GetMessagesQuery(id, userContext.RequireUserId(), new CursorPageRequest(limit, before, after, sort));
        return (await mediator.Send(query, ct)).ToResponse(http);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> SendMessage(
        Guid id, SendMessageRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new SendMessageCommand(id, userContext.RequireUserId(), request.Body), ct)).ToResponse(http);

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteMessage(
        Guid id, Guid messageId, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        // Error kinds carry the semantics: sender-only violation → 403; conversation/message not found
        // or caller not a participant → 404 (we never reveal other players' conversations exist).
        var result = await mediator.Send(new DeleteMessageCommand(id, messageId, userContext.RequireUserId()), ct);
        return result.ToResponse(http);
    }

    private static async Task<Results<Ok<CreatedInvite>, ProblemHttpResult>> CreateInvite(
        Guid id, CreateInviteRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateInviteCommand(id, userContext.RequireUserId(), request.InviteeId), ct);
        return result.IsSuccess
            ? TypedResults.Ok(new CreatedInvite(result.Value))
            : Result<CreatedInvite>.Failure(result.Errors).ToResponse(http);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> AcceptInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new AcceptInviteCommand(id, userContext.RequireUserId()), ct)).ToResponse(http);

    private static async Task<Results<NoContent, ProblemHttpResult>> DeclineInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new DeclineInviteCommand(id, userContext.RequireUserId()), ct)).ToResponse(http);

    private static async Task<Results<NoContent, ProblemHttpResult>> CancelInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new CancelInviteCommand(id, userContext.RequireUserId()), ct)).ToResponse(http);

    // The same feed for admin monitoring, deleted messages included and flagged.
    private static async Task<Results<Ok<CursorPage<MessageDto>>, ProblemHttpResult>> GetAdminMessages(
        Guid id, IMediator mediator, HttpContext http, CancellationToken ct,
        [FromQuery] int limit = ListLimits.DefaultLimit, [FromQuery] string? before = null, [FromQuery] string? after = null,
        [FromQuery] string? sort = null)
    {
        var query = new GetAdminConversationMessagesQuery(id, new CursorPageRequest(limit, before, after, sort));
        return (await mediator.Send(query, ct)).ToResponse(http);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> AdminBroadcast(
        Guid id, AdminBroadcastRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new AdminBroadcastCommand(id, userContext.RequireUserId(), request.Body), ct)).ToResponse(http);
}

// The bounds of a field are stated for the API document, so a client knows them before it sends; the validators stay the
// check (a blank text is refused there too).

public sealed record SendMessageRequest([property: StringLength(Message.MaxBodyLength, MinimumLength = 1)] string Body);

/// <summary>An invite of the conversation's other participant — the invitee.</summary>
public sealed record CreateInviteRequest(Guid InviteeId);

public sealed record AdminBroadcastRequest([property: StringLength(Message.MaxBodyLength, MinimumLength = 1)] string Body);

public sealed record StartConversationRequest(Guid OtherPlayerId);

/// <summary>The conversation of the caller and the other player: the one they had, or the one just made.</summary>
public sealed record StartedConversation(Guid ConversationId);

/// <summary>The invite just made.</summary>
public sealed record CreatedInvite(Guid InviteId);

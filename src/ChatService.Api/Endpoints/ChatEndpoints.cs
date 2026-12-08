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
using Errors = TurnBasedGame.ChatService.Domain.Errors.DomainErrors;

namespace TurnBasedGame.ChatService.Api.Endpoints;

public static class ChatEndpoints
{
    /// <summary>The tag of the conversations and their messages in the API document.</summary>
    public const string ConversationsTag = "Conversations";

    /// <summary>The tag of the invites in the API document.</summary>
    public const string InvitesTag = "Invites";

    public static IEndpointRouteBuilder MapChatEndpoints(this IEndpointRouteBuilder app)
    {
        // Each route declares the refusals of its handler and its domain with their codes; the platform adds those it gives
        // a route by what it is (a value it binds, a caller it requires, a body it takes, a dependency it reaches).
        var conversations = app.MapGroup("/conversations").WithTags(ConversationsTag).RequireAuthorization();

        conversations.MapGet("/", GetConversations).WithName(nameof(GetConversations));
        conversations.MapPost("/", StartConversation).WithName(nameof(StartConversation));
        conversations.MapGet("/{id:guid}/messages", GetMessages).WithName(nameof(GetMessages))
            .ProducesError(StatusCodes.Status404NotFound, Errors.Conversation.NotFoundCode);
        conversations.MapPost("/{id:guid}/messages", SendMessage).WithName(nameof(SendMessage))
            .ProducesError(StatusCodes.Status404NotFound, Errors.Conversation.NotFoundCode);
        conversations.MapDelete("/{id:guid}/messages/{messageId:guid}", DeleteMessage).WithName(nameof(DeleteMessage))
            .ProducesError(StatusCodes.Status403Forbidden, Errors.Message.NotSenderCode)
            .ProducesError(StatusCodes.Status404NotFound, Errors.Conversation.NotFoundCode, Errors.Message.NotFoundCode);
        conversations.MapPost("/{id:guid}/invites", CreateInvite).WithName(nameof(CreateInvite))
            .ProducesError(StatusCodes.Status404NotFound, Errors.Conversation.NotFoundCode, Errors.Conversation.NotParticipantCode)
            .ProducesError(StatusCodes.Status409Conflict, Errors.Invite.AlreadyPendingCode, PlatformErrorCodes.ConcurrencyConflict);

        var invites = app.MapGroup("/invites").WithTags(InvitesTag).RequireAuthorization();

        invites.MapGet("/mine", GetMyInvites).WithName(nameof(GetMyInvites));
        invites.MapGet("/{id:guid}", GetInvite).WithName(nameof(GetInvite))
            .ProducesError(StatusCodes.Status404NotFound, Errors.Invite.NotFoundCode);
        invites.MapPost("/{id:guid}/accept", AcceptInvite).WithName(nameof(AcceptInvite))
            .AnswersAnInvite(Errors.Invite.NotInviteeCode, Errors.Invite.NotPendingCode, Errors.Invite.ExpiredCode);
        invites.MapPost("/{id:guid}/decline", DeclineInvite).WithName(nameof(DeclineInvite))
            .AnswersAnInvite(Errors.Invite.NotInviteeCode, Errors.Invite.NotPendingCode);
        invites.MapPost("/{id:guid}/cancel", CancelInvite).WithName(nameof(CancelInvite))
            .AnswersAnInvite(Errors.Invite.NotInviterCode, Errors.Invite.NotPendingCode);

        var admin = app.MapGroup("/admin/conversations").WithTags(ConversationsTag).RequireAuthorization(PlatformPolicies.Admin);

        admin.MapGet("/{id:guid}/messages", GetAdminMessages).WithName(nameof(GetAdminMessages))
            .ProducesError(StatusCodes.Status404NotFound, Errors.Conversation.NotFoundCode);
        admin.MapPost("/{id:guid}/broadcast", AdminBroadcast).WithName(nameof(AdminBroadcast))
            .ProducesError(StatusCodes.Status404NotFound, Errors.Conversation.NotFoundCode);

        return app;
    }

    // An answer to an invite is refused as an invite missing or not the caller's (404), one the other participant answers
    // (403), or one no longer pending — or, to accept, past its time — or changed by a concurrent answer (409).
    private static RouteHandlerBuilder AnswersAnInvite(this RouteHandlerBuilder route, string notTheirs, params string[] conflicts) => route
        .ProducesError(StatusCodes.Status403Forbidden, notTheirs)
        .ProducesError(StatusCodes.Status404NotFound, Errors.Invite.NotFoundCode)
        .ProducesError(StatusCodes.Status409Conflict, [.. conflicts, PlatformErrorCodes.ConcurrencyConflict]);

    /// <summary>List the caller's conversations</summary>
    /// <remarks>Every conversation the caller is one of the two players of.</remarks>
    internal static async Task<Ok<List<ConversationDto>>> GetConversations(IMediator mediator, IUserContext userContext, CancellationToken ct)
        => TypedResults.Ok(await mediator.Send(new GetConversationsQuery(userContext.RequireUserId()), ct));

    /// <summary>Start a conversation with another player</summary>
    /// <remarks>The caller's conversation with that player: the one they had, or one made now — a pair has one.</remarks>
    /// <param name="request">The other player.</param>
    internal static async Task<Results<Ok<StartedConversation>, ProblemHttpResult>> StartConversation(
        StartConversationRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new StartConversationCommand(userContext.RequireUserId(), request.OtherPlayerId), ct);
        return result.IsSuccess
            ? TypedResults.Ok(new StartedConversation(result.Value))
            : Result<StartedConversation>.Failure(result.Errors).ToResponse(http);
    }

    /// <summary>Read one of the caller's invites</summary>
    /// <remarks>An invite the caller is neither side of is answered as one that does not exist.</remarks>
    /// <param name="id">The invite's id.</param>
    internal static async Task<Results<Ok<InviteDto>, ProblemHttpResult>> GetInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new GetInviteQuery(id, userContext.RequireUserId()), ct)).ToResponse(http);

    /// <summary>List the caller's active invites</summary>
    /// <remarks>The invites the caller made or got that are still pending and not past their time, newest first, at most 100.</remarks>
    internal static async Task<Ok<List<InviteDto>>> GetMyInvites(IMediator mediator, IUserContext userContext, CancellationToken ct)
        => TypedResults.Ok(await mediator.Send(new GetMyInvitesQuery(userContext.RequireUserId()), ct));

    /// <summary>Read a conversation's messages</summary>
    /// <remarks>
    /// A feed read by its cursor, newest first: <c>before</c> scrolls back, <c>after</c> reads what arrived since. A
    /// message its sender deleted is not in it.
    /// </remarks>
    /// <param name="id">The conversation's id.</param>
    /// <param name="sort">The order: <c>-id</c>, the default — the newest first — or <c>id</c>.</param>
    internal static async Task<Results<Ok<CursorPage<MessageDto>>, ProblemHttpResult>> GetMessages(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct,
        [FromQuery] int limit = ListLimits.DefaultLimit, [FromQuery] string? before = null, [FromQuery] string? after = null,
        [FromQuery] string? sort = null)
    {
        var query = new GetMessagesQuery(id, userContext.RequireUserId(), new CursorPageRequest(limit, before, after, sort));
        return (await mediator.Send(query, ct)).ToResponse(http);
    }

    /// <summary>Send a message to a conversation</summary>
    /// <remarks>The other player is pushed it at once.</remarks>
    /// <param name="id">The conversation's id.</param>
    /// <param name="request">The message.</param>
    internal static async Task<Results<NoContent, ProblemHttpResult>> SendMessage(
        Guid id, SendMessageRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new SendMessageCommand(id, userContext.RequireUserId(), request.Body), ct)).ToResponse(http);

    /// <summary>Delete one of the caller's messages</summary>
    /// <remarks>Only its sender deletes a message; it leaves the players' reading, and an admin's still shows it, marked.</remarks>
    /// <param name="id">The conversation's id.</param>
    /// <param name="messageId">The message's id.</param>
    internal static async Task<Results<NoContent, ProblemHttpResult>> DeleteMessage(
        Guid id, Guid messageId, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteMessageCommand(id, messageId, userContext.RequireUserId()), ct);
        return result.ToResponse(http);
    }

    /// <summary>Invite the other player of a conversation to a game</summary>
    /// <remarks>
    /// A conversation holds one pending invite at a time; one past its time is closed as expired and the new one made.
    /// </remarks>
    /// <param name="id">The conversation's id.</param>
    /// <param name="request">The player invited.</param>
    internal static async Task<Results<Ok<CreatedInvite>, ProblemHttpResult>> CreateInvite(
        Guid id, CreateInviteRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateInviteCommand(id, userContext.RequireUserId(), request.InviteeId), ct);
        return result.IsSuccess
            ? TypedResults.Ok(new CreatedInvite(result.Value))
            : Result<CreatedInvite>.Failure(result.Errors).ToResponse(http);
    }

    /// <summary>Accept an invite</summary>
    /// <remarks>Only its invitee, while it is pending and before its time; the game is made from it.</remarks>
    /// <param name="id">The invite's id.</param>
    internal static async Task<Results<NoContent, ProblemHttpResult>> AcceptInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new AcceptInviteCommand(id, userContext.RequireUserId()), ct)).ToResponse(http);

    /// <summary>Decline an invite</summary>
    /// <remarks>Only its invitee, while it is pending.</remarks>
    /// <param name="id">The invite's id.</param>
    internal static async Task<Results<NoContent, ProblemHttpResult>> DeclineInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new DeclineInviteCommand(id, userContext.RequireUserId()), ct)).ToResponse(http);

    /// <summary>Withdraw an invite</summary>
    /// <remarks>Only its inviter, while it is pending.</remarks>
    /// <param name="id">The invite's id.</param>
    internal static async Task<Results<NoContent, ProblemHttpResult>> CancelInvite(
        Guid id, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new CancelInviteCommand(id, userContext.RequireUserId()), ct)).ToResponse(http);

    /// <summary>Read any conversation's messages as an admin</summary>
    /// <remarks>The players' feed, the messages their senders deleted included and marked.</remarks>
    /// <param name="id">The conversation's id.</param>
    /// <param name="sort">The order: <c>-id</c>, the default — the newest first — or <c>id</c>.</param>
    internal static async Task<Results<Ok<CursorPage<MessageDto>>, ProblemHttpResult>> GetAdminMessages(
        Guid id, IMediator mediator, HttpContext http, CancellationToken ct,
        [FromQuery] int limit = ListLimits.DefaultLimit, [FromQuery] string? before = null, [FromQuery] string? after = null,
        [FromQuery] string? sort = null)
    {
        var query = new GetAdminConversationMessagesQuery(id, new CursorPageRequest(limit, before, after, sort));
        return (await mediator.Send(query, ct)).ToResponse(http);
    }

    /// <summary>Post the platform's message to a conversation</summary>
    /// <remarks>An admin's message, sent in the platform's name — no player is its sender.</remarks>
    /// <param name="id">The conversation's id.</param>
    /// <param name="request">The message.</param>
    internal static async Task<Results<NoContent, ProblemHttpResult>> AdminBroadcast(
        Guid id, AdminBroadcastRequest request, IMediator mediator, IUserContext userContext, HttpContext http, CancellationToken ct)
        => (await mediator.Send(new AdminBroadcastCommand(id, userContext.RequireUserId(), request.Body), ct)).ToResponse(http);
}

// The bounds of a field are stated for the API document, so a client knows them before it sends; the validators stay the
// check (a blank text is refused there too).

/// <summary>A message to send.</summary>
/// <param name="Body">Its text; not blank.</param>
public sealed record SendMessageRequest([property: StringLength(Message.MaxBodyLength, MinimumLength = 1)] string Body);

/// <summary>An invite to make.</summary>
/// <param name="InviteeId">The player invited — the conversation's other player.</param>
public sealed record CreateInviteRequest(Guid InviteeId);

/// <summary>The platform's message to post.</summary>
/// <param name="Body">Its text; not blank.</param>
public sealed record AdminBroadcastRequest([property: StringLength(Message.MaxBodyLength, MinimumLength = 1)] string Body);

/// <summary>A conversation to start.</summary>
/// <param name="OtherPlayerId">The player to talk to — another than the caller.</param>
public sealed record StartConversationRequest(Guid OtherPlayerId);

/// <summary>The conversation of the caller and the other player: the one they had, or the one just made.</summary>
/// <param name="ConversationId">The conversation's id.</param>
public sealed record StartedConversation(Guid ConversationId);

/// <summary>The invite just made.</summary>
/// <param name="InviteId">The invite's id.</param>
public sealed record CreatedInvite(Guid InviteId);

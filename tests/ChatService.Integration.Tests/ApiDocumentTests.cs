using System.Globalization;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// The service's API document, which a client's types are generated from: every answer of every route — the success's
/// type, the route's own refusals and those the platform gives it — each error the platform's problem, and the bounds of
/// a request's fields in its schema. A type's name in the document is the client's name of it, so the tests name it as
/// the client sees it.
/// </summary>
[TestFixture]
public sealed class ApiDocumentTests : ChatWebAppTestBase
{
    // The refusals each route's handler and domain may answer: 404 a conversation or an invite that is missing or not the
    // caller's, 403 an action that is another participant's, 409 an invite no longer pending or one already pending. The
    // platform's own — 400, 401, 403 of a policy, 413, 415, 429, 503 — it adds by what the route is.
    private static readonly Dictionary<string, int[]> DomainRefusals = new()
    {
        ["GET /conversations/{id}/messages"] = [404],
        ["POST /conversations/{id}/messages"] = [404],
        ["DELETE /conversations/{id}/messages/{messageId}"] = [403, 404],
        ["POST /conversations/{id}/invites"] = [404, 409],
        ["GET /invites/{id}"] = [404],
        ["POST /invites/{id}/accept"] = [403, 404, 409],
        ["POST /invites/{id}/decline"] = [403, 404, 409],
        ["POST /invites/{id}/cancel"] = [403, 404, 409],
        ["GET /admin/conversations/{id}/messages"] = [404],
        ["POST /admin/conversations/{id}/broadcast"] = [404],
    };

    private JsonElement _document;

    [OneTimeSetUp]
    public async Task ReadTheDocument()
    {
        using var client = Anonymous();
        _document = await ApiDocumentChecks.ReadAsync(client);
    }

    [Test]
    public void TheDocument_ShouldNameEveryAnswer()
    {
        ApiDocumentChecks.ProblemsOf(_document).ShouldBeNone();
    }

    [Test]
    public void EveryRoute_ShouldDeclareTheRefusalsOfItsDomain()
    {
        var paths = _document.GetProperty("paths");

        DomainRefusals
            .SelectMany(route => route.Value
                .Where(status => !Answers(paths, route.Key).Contains(status.ToString(CultureInfo.InvariantCulture)))
                .Select(status => $"{route.Key}: no {status}"))
            .ShouldBeNone();
    }

    [TestCase("POST /conversations", "StartedConversation")]
    [TestCase("POST /conversations/{id}/invites", "CreatedInvite")]
    public void ASuccessNamingWhatItMade_ShouldBeATypeOfItsOwn(string route, string schema)
    {
        var success = Operation(route).GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json");

        success.GetProperty("schema").GetProperty("$ref").GetString().Should().Be($"#/components/schemas/{schema}");
    }

    // The validators stay the check; the schema tells a client the same bounds before it sends.
    [TestCase("SendMessageRequest")]
    [TestCase("AdminBroadcastRequest")]
    public void AMessagesBody_ShouldCarryItsBoundsInTheSchema(string request)
    {
        var body = _document.GetProperty("components").GetProperty("schemas").GetProperty(request)
            .GetProperty("properties").GetProperty("body");

        body.TryGetProperty("minLength", out var minLength).Should().BeTrue(body.GetRawText());
        minLength.GetInt32().Should().Be(1);
        body.TryGetProperty("maxLength", out var maxLength).Should().BeTrue(body.GetRawText());
        maxLength.GetInt32().Should().Be(Message.MaxBodyLength);
    }

    // An operation by its method and path as the document names them ("POST /conversations").
    private JsonElement Operation(string route)
    {
        var separator = route.IndexOf(' ', StringComparison.Ordinal);
        var (method, path) = (route[..separator].ToLowerInvariant(), route[(separator + 1)..]);
        var paths = _document.GetProperty("paths");
        paths.TryGetProperty(path, out var operations).Should()
            .BeTrue($"the document names {path}; it names {string.Join(", ", paths.EnumerateObject().Select(p => p.Name))}");
        return operations.GetProperty(method);
    }

    // The statuses an operation answers, by its method and path as the document names them ("POST /invites/{id}/accept").
    private static List<string> Answers(JsonElement paths, string route)
    {
        var separator = route.IndexOf(' ', StringComparison.Ordinal);
        var (method, path) = (route[..separator], route[(separator + 1)..]);
        return paths.TryGetProperty(path, out var item)
            ? [.. item.EnumerateObject()
                .Where(operation => operation.Name.Equals(method, StringComparison.OrdinalIgnoreCase))
                .SelectMany(operation => operation.Value.GetProperty("responses").EnumerateObject())
                .Select(answer => answer.Name)]
            : [];
    }
}

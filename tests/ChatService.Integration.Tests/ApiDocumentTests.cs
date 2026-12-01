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

    // The route's own refusals come from its handler and its domain (404 a conversation or an invite that is missing or
    // not the caller's, 403 an action that is another participant's, 409 an invite no longer pending or one already
    // pending); the platform's — 400 a value it binds, 401 no caller, 403 not an admin, 413 and 415 a body, 503 a
    // dependency down — come from what the route is.
    [TestCase("get", "/conversations", new[] { "200", "401", "503" })]
    [TestCase("post", "/conversations", new[] { "200", "400", "401", "413", "415", "503" })]
    [TestCase("get", "/conversations/{id}/messages", new[] { "200", "400", "401", "404", "503" })]
    [TestCase("post", "/conversations/{id}/messages", new[] { "204", "400", "401", "404", "413", "415", "503" })]
    [TestCase("delete", "/conversations/{id}/messages/{messageId}", new[] { "204", "401", "403", "404", "503" })]
    [TestCase("post", "/conversations/{id}/invites", new[] { "200", "400", "401", "404", "409", "413", "415", "503" })]
    [TestCase("get", "/invites/mine", new[] { "200", "401", "503" })]
    [TestCase("get", "/invites/{id}", new[] { "200", "401", "404", "503" })]
    [TestCase("post", "/invites/{id}/accept", new[] { "204", "401", "403", "404", "409", "503" })]
    [TestCase("post", "/invites/{id}/decline", new[] { "204", "401", "403", "404", "409", "503" })]
    [TestCase("post", "/invites/{id}/cancel", new[] { "204", "401", "403", "404", "409", "503" })]
    [TestCase("get", "/admin/conversations/{id}/messages", new[] { "200", "400", "401", "403", "404", "503" })]
    [TestCase("post", "/admin/conversations/{id}/broadcast", new[] { "204", "400", "401", "403", "404", "413", "415", "503" })]
    public void ARoute_ShouldNameEveryAnswerItMayGive(string method, string path, string[] statuses)
    {
        Responses(method, path).EnumerateObject().Select(response => response.Name).Should().Equal(statuses);
    }

    [TestCase("post", "/conversations", "StartedConversation")]
    [TestCase("post", "/conversations/{id}/invites", "CreatedInvite")]
    public void ASuccessNamingWhatItMade_ShouldBeATypeOfItsOwn(string method, string path, string schema)
    {
        var success = Responses(method, path).GetProperty("200").GetProperty("content").GetProperty("application/json");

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

    private JsonElement Responses(string method, string path)
    {
        var paths = _document.GetProperty("paths");
        paths.TryGetProperty(path, out var operations).Should()
            .BeTrue($"the document names {path}; it names {string.Join(", ", paths.EnumerateObject().Select(p => p.Name))}");
        return operations.GetProperty(method).GetProperty("responses");
    }
}

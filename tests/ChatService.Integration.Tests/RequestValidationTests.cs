using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Each chat validator reports its failures under the request's own field names (camelCase, as the client
/// sent them) with a stable code, so the frontend can bind every error to its input. The shape itself is
/// proven in the libs; here — that this service's validators name the right fields.
/// </summary>
[TestFixture]
public sealed class RequestValidationTests : ChatWebAppTestBase
{
    [Test]
    public async Task SendMessage_EmptyBody_ShouldNameTheBodyField()
    {
        var player = Guid.CreateVersion7();

        var response = await AsPlayer(player).PostAsJsonAsync($"/conversations/{Guid.CreateVersion7()}/messages", new { body = "" });

        var error = await SingleErrorAsync(response);
        error.GetProperty("field").GetString().Should().Be("body");
        error.GetProperty("code").GetString().Should().Be("Validation.NotEmpty");
    }

    [Test]
    public async Task StartConversation_WithYourself_ShouldNameTheOtherPlayerField()
    {
        var player = Guid.CreateVersion7();

        var response = await AsPlayer(player).PostAsJsonAsync("/conversations", new { otherPlayerId = player });

        var error = await SingleErrorAsync(response);
        error.GetProperty("field").GetString().Should().Be("otherPlayerId");
        error.GetProperty("code").GetString().Should().Be("Validation.NotEqual");
    }

    [Test]
    public async Task CreateInvite_ForYourself_ShouldNameTheInviteeField()
    {
        var player = Guid.CreateVersion7();

        var response = await AsPlayer(player).PostAsJsonAsync($"/conversations/{Guid.CreateVersion7()}/invites", new { inviteeId = player });

        var error = await SingleErrorAsync(response);
        error.GetProperty("field").GetString().Should().Be("inviteeId");
        error.GetProperty("code").GetString().Should().Be("Validation.NotEqual");
    }

    [Test]
    public async Task AdminBroadcast_EmptyBody_ShouldNameTheBodyField()
    {
        var admin = Guid.CreateVersion7();

        var response = await AsAdmin(admin).PostAsJsonAsync($"/admin/conversations/{Guid.CreateVersion7()}/broadcast", new { body = "" });

        var error = await SingleErrorAsync(response);
        error.GetProperty("field").GetString().Should().Be("body");
        error.GetProperty("message").GetString().Should().Be("Broadcast body cannot be empty.");
    }

    [Test]
    public async Task SendMessage_AtItsLongest_ShouldBeSent_AndOneLongerRefusedUnderTheField()
    {
        var player = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(player, Guid.CreateVersion7());
        var longest = new string('m', Message.MaxBodyLength);
        using var client = AsPlayer(player);

        var tooLong = await client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = longest + "m" });
        var sent = await client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = longest });

        var error = await SingleErrorAsync(tooLong);
        error.GetProperty("field").GetString().Should().Be("body");
        error.GetProperty("code").GetString().Should().Be("Validation.MaximumLength");
        sent.StatusCode.Should().Be(HttpStatusCode.NoContent, await sent.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task AdminBroadcast_AtItsLongest_ShouldBeSent_AndOneLongerRefusedUnderTheField()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());
        var longest = new string('b', Message.MaxBodyLength);
        using var admin = AsAdmin(Guid.CreateVersion7());

        var tooLong = await admin.PostAsJsonAsync($"/admin/conversations/{conversationId}/broadcast", new { body = longest + "b" });
        var sent = await admin.PostAsJsonAsync($"/admin/conversations/{conversationId}/broadcast", new { body = longest });

        var error = await SingleErrorAsync(tooLong);
        error.GetProperty("field").GetString().Should().Be("body");
        error.GetProperty("code").GetString().Should().Be("Validation.MaximumLength");
        sent.StatusCode.Should().Be(HttpStatusCode.NoContent, await sent.Content.ReadAsStringAsync());
    }

    private static async Task<JsonElement> SingleErrorAsync(HttpResponseMessage response) =>
        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest, "General.Validation"))
            .GetProperty("errors").EnumerateArray().Single();
}

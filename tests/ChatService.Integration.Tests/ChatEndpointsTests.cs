using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;
using Platform.Shared.Security;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// HTTP-level tests for the chat endpoints: participant ownership on conversation/invite
/// reads, non-participant write rejection, invite-transition authorization, and admin-scope
/// enforcement (401 anonymous, 403 non-admin).
/// </summary>
[TestFixture]
public sealed class ChatEndpointsTests : ChatWebAppTestBase
{
    // ---- Messages ----

    [Test]
    public async Task GetMessages_AsParticipant_Returns200()
    {
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());

        using var client = AsPlayer(alice);
        var response = await client.GetAsync($"/conversations/{conversationId}/messages?limit=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task GetMessages_AsNonParticipant_Returns404()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = AsPlayer(Guid.CreateVersion7()); // a stranger
        var response = await client.GetAsync($"/conversations/{conversationId}/messages?limit=10");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task GetMessages_Anonymous_Returns401()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = Anonymous();
        var response = await client.GetAsync($"/conversations/{conversationId}/messages?limit=10");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // A subject that names no account — the empty id — is no caller: every route refuses it as the platform does.
    [TestCase("/conversations")]
    [TestCase("/invites/mine")]
    public async Task ASubjectOfTheEmptyId_ShouldBeUnauthenticated(string path)
    {
        using var client = AsPlayer(Guid.Empty);
        var response = await client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errorCode").GetString()
            .Should().Be(UserContext.UnauthenticatedErrorCode);
    }

    [TestCase("Привет, мир")]
    [TestCase("你好，世界")]
    [TestCase("こんにちは")]
    [TestCase("مرحبا بالعالم")]
    [TestCase("👋🌍")]
    [TestCase("👩‍💻 👍🏽 🇯🇵")] // a joined sequence, a skin tone, a flag: several code points each
    public async Task AMessage_ShouldComeBackIntact_WhateverItsScript(string body)
    {
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        using var client = AsPlayer(alice);

        var sent = await client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body });

        sent.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await client.GetFromJsonAsync<JsonElement>($"/conversations/{conversationId}/messages");
        page.GetProperty("items")[0].GetProperty("body").GetString().Should().Be(body);
    }

    [Test]
    public async Task SendMessage_AsNonParticipant_Returns404()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = AsPlayer(Guid.CreateVersion7()); // a stranger
        var response = await client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = "intruder" });

        // Non-participant writes are hidden as 404, consistent with the read endpoints — we never
        // reveal that a conversation the caller is not part of exists.
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ---- Delete message ----

    [Test]
    public async Task DeleteMessage_BySender_Returns204()
    {
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        var messageId = await SeedMessageAsync(conversationId, alice, "mine to delete");

        using var client = AsPlayer(alice);
        var response = await client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task DeleteMessage_ByOtherParticipant_Returns403()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, bob);
        var messageId = await SeedMessageAsync(conversationId, alice, "alice's message");

        using var client = AsPlayer(bob); // a participant, but not the sender
        var response = await client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task DeleteMessage_ByNonParticipant_Returns404()
    {
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        var messageId = await SeedMessageAsync(conversationId, alice, "alice's message");

        using var client = AsPlayer(Guid.CreateVersion7()); // a stranger
        var response = await client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task DeleteMessage_Anonymous_Returns401()
    {
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        var messageId = await SeedMessageAsync(conversationId, alice, "alice's message");

        using var client = Anonymous();
        var response = await client.DeleteAsync($"/conversations/{conversationId}/messages/{messageId}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // ---- Invites ----

    [Test]
    public async Task GetInvite_AsParticipant_Returns200()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(inviter, invitee);
        var inviteId = await SeedInviteAsync(conversationId, inviter, invitee);

        using var client = AsPlayer(invitee);
        var response = await client.GetAsync($"/invites/{inviteId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task GetInvite_AsNonParticipant_Returns404()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(inviter, invitee);
        var inviteId = await SeedInviteAsync(conversationId, inviter, invitee);

        using var client = AsPlayer(Guid.CreateVersion7()); // a stranger
        var response = await client.GetAsync($"/invites/{inviteId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task AcceptInvite_AsNonInvitee_Returns403()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(inviter, invitee);
        var inviteId = await SeedInviteAsync(conversationId, inviter, invitee);

        using var client = AsPlayer(inviter); // a participant, but not the invitee — only the invitee may accept
        var response = await client.PostAsync($"/invites/{inviteId}/accept", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task CancelInvite_AsNonInviter_Returns403()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(inviter, invitee);
        var inviteId = await SeedInviteAsync(conversationId, inviter, invitee);

        using var client = AsPlayer(invitee); // invitee cannot cancel; only the inviter can — authorization failure
        var response = await client.PostAsync($"/invites/{inviteId}/cancel", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // ---- Admin ----

    [Test]
    public async Task AdminMessages_AsAdmin_Returns200()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = AsAdmin(Guid.CreateVersion7());
        var response = await client.GetAsync($"/admin/conversations/{conversationId}/messages?limit=10");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task AdminMessages_AsNonAdmin_Returns403()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = AsPlayer(Guid.CreateVersion7());
        var response = await client.GetAsync($"/admin/conversations/{conversationId}/messages?limit=10");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task AdminBroadcast_Anonymous_Returns401()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = Anonymous();
        var response = await client.PostAsJsonAsync($"/admin/conversations/{conversationId}/broadcast", new { body = "maintenance at 22:00" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task AdminBroadcast_AsAdmin_Returns200()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());

        using var client = AsAdmin(Guid.CreateVersion7());
        var response = await client.PostAsJsonAsync($"/admin/conversations/{conversationId}/broadcast", new { body = "maintenance at 22:00" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

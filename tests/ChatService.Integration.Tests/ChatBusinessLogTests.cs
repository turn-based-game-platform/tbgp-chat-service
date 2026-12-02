using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Application.Logging;
using TurnBasedGame.ChatService.Domain.Errors;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// The chat's business lines, read as the platform writes them: each invite milestone and an admin's broadcast write one
/// line naming what they are about, a refused action writes none, and no content reaches the logs at any level.
/// </summary>
[TestFixture]
public sealed class ChatBusinessLogTests : ChatWebAppTestBase
{
    // The test host logs Warning and above; this provider takes every level, so "not in the logs" covers Debug and Trace.
    protected override void ConfigureTestServices(IServiceCollection services) =>
        services.AddLogging(logging => logging.AddFakeLogging().AddFilter<FakeLoggerProvider>(null, LogLevel.Trace));

    [Test]
    public async Task TheInviteMilestones_ShouldEachWriteALine_NamingTheInvite()
    {
        TestLog.Arrange("a conversation of Alice and Bob");
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, bob);
        using var asAlice = AsPlayer(alice);
        using var asBob = AsPlayer(bob);

        TestLog.Act("invites accepted, declined, cancelled, and one replaced once its time is up");
        var accepted = await InviteAsync(asAlice, conversationId, bob);
        await AnswerAsync(asBob, accepted, "accept");
        var declined = await InviteAsync(asAlice, conversationId, bob);
        await AnswerAsync(asBob, declined, "decline");
        var cancelled = await InviteAsync(asAlice, conversationId, bob);
        await AnswerAsync(asAlice, cancelled, "cancel");
        var expired = await InviteAsync(asAlice, conversationId, bob);
        await ExpireInviteAsync(expired);
        var replacing = await InviteAsync(asAlice, conversationId, bob);

        TestLog.Assert("one line per milestone, by the invite's id; the created line names the invitee");
        Lines(nameof(ChatLog.InviteAccepted), "InviteId", accepted).Should().ContainSingle();
        Lines(nameof(ChatLog.InviteDeclined), "InviteId", declined).Should().ContainSingle();
        Lines(nameof(ChatLog.InviteCancelled), "InviteId", cancelled).Should().ContainSingle();
        Lines(nameof(ChatLog.InviteExpired), "InviteId", expired).Should().ContainSingle();
        var created = Lines(nameof(ChatLog.InviteCreated), "InviteId", replacing).Should().ContainSingle().Subject;
        created.Level.Should().Be(LogLevel.Information);
        created.StructuredState.Should().Contain(new KeyValuePair<string, string?>("InviteeId", bob.ToString()));
    }

    [Test]
    public async Task ARefusedAnswer_ShouldWriteNoLine()
    {
        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var inviteId = await SeedInviteAsync(await SeedConversationAsync(alice, bob), alice, bob);

        using var asAlice = AsPlayer(alice); // the inviter: only the invitee may accept
        var response = await asAlice.PostAsync($"/invites/{inviteId}/accept", null);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, DomainErrors.Invite.NotInvitee(inviteId).Code);
        Lines(nameof(ChatLog.InviteAccepted), "InviteId", inviteId).Should().BeEmpty();
    }

    [Test]
    public async Task AnAdminBroadcast_ShouldWriteALine_WithoutItsBody()
    {
        var conversationId = await SeedConversationAsync(Guid.CreateVersion7(), Guid.CreateVersion7());
        var body = $"broadcast-{Guid.CreateVersion7():N}";

        using var admin = AsAdmin(Guid.CreateVersion7());
        var response = await admin.PostAsJsonAsync($"/admin/conversations/{conversationId}/broadcast", new { body });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Lines(nameof(ChatLog.AdminBroadcastSent), "ConversationId", conversationId).Should().ContainSingle();
        Logs().Should().NotContain(record => Mentions(record, body));
    }

    [Test]
    public async Task AMessagesText_ShouldNotReachTheLogs_AtAnyLevel()
    {
        TestLog.Arrange("a conversation and a text no other test writes");
        var alice = Guid.CreateVersion7();
        var conversationId = await SeedConversationAsync(alice, Guid.CreateVersion7());
        var text = $"private-{Guid.CreateVersion7():N}";

        TestLog.Act("send it and read it back");
        using var client = AsPlayer(alice);
        (await client.PostAsJsonAsync($"/conversations/{conversationId}/messages", new { body = text }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        var page = await client.GetFromJsonAsync<JsonElement>($"/conversations/{conversationId}/messages");

        TestLog.Assert("the read returned the text, the command's own lines were captured, and none of them holds it");
        page.GetProperty("items")[0].GetProperty("body").GetString().Should().Be(text);
        Logs().Should().Contain(record => record.Message.Contains(nameof(SendMessageCommand)));
        Logs().Should().NotContain(record => Mentions(record, text));
    }

    private static async Task<Guid> InviteAsync(HttpClient inviter, Guid conversationId, Guid invitee)
    {
        var response = await inviter.PostAsJsonAsync($"/conversations/{conversationId}/invites", new { inviteeId = invitee });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("inviteId").GetGuid();
    }

    private static async Task AnswerAsync(HttpClient player, Guid inviteId, string action)
    {
        var response = await player.PostAsync($"/invites/{inviteId}/{action}", null);
        response.StatusCode.Should().Be(HttpStatusCode.NoContent, await response.Content.ReadAsStringAsync());
    }

    private IReadOnlyList<FakeLogRecord> Logs() => Factory.Services.GetFakeLogCollector().GetSnapshot();

    /// <summary>The business lines of that name about that id.</summary>
    private List<FakeLogRecord> Lines(string name, string key, Guid id) =>
        [.. Logs().Where(record => record.Id.Name == name
            && record.StructuredState != null
            && record.StructuredState.Contains(new KeyValuePair<string, string?>(key, id.ToString())))];

    private static bool Mentions(FakeLogRecord record, string text) =>
        record.Message.Contains(text, StringComparison.Ordinal)
        || (record.Exception?.ToString().Contains(text, StringComparison.Ordinal) ?? false)
        || (record.StructuredState?.Any(pair => pair.Value?.Contains(text, StringComparison.Ordinal) ?? false) ?? false)
        || record.Scopes.Any(scope => scope?.ToString()?.Contains(text, StringComparison.Ordinal) ?? false);
}

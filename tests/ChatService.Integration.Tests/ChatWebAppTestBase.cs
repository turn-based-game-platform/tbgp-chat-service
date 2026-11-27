using MediatR;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Application.Commands.CreateInvite;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// HTTP harness: boots the real chat Api (via <see cref="WebApplicationFactory{T}"/>)
/// against the shared containers, signed in by request header instead of JWT Bearer.
/// </summary>
public abstract class ChatWebAppTestBase
{
    protected WebApplicationFactory<Program> Factory { get; private set; } = null!;

    [OneTimeSetUp]
    public void BaseOneTimeSetUp()
    {
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UsePlatformTestHost(SharedTestInfrastructure.ConnectionString, SharedTestInfrastructure.RedisConnectionString);

            builder.ConfigureTestServices(services =>
            {
                services.AddPlatformTestAuthentication();
                ConfigureTestServices(services);
            });
        });
    }

    /// <summary>Adds or replaces services of the real app for one fixture. Runs after the harness's own.</summary>
    protected virtual void ConfigureTestServices(IServiceCollection services)
    {
    }

    [OneTimeTearDown]
    public async Task BaseOneTimeTearDown()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }
    }

    protected HttpClient Anonymous() => Factory.CreateClient();

    protected HttpClient AsPlayer(Guid playerId) => Factory.CreateClient().SignedInAs(playerId);

    protected HttpClient AsAdmin(Guid adminId) => Factory.CreateClient().SignedInAs(adminId, "openid platform.admin");

    protected async Task<Guid> SeedConversationAsync(Guid participantA, Guid participantB)
    {
        using var scope = Factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var conversation = Conversation.Create(participantA, participantB, DateTime.UtcNow);
        await repo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();
        return conversation.Id;
    }

    protected async Task<Guid> SeedMessageAsync(Guid conversationId, Guid senderId, string body)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var message = Message.Create(conversationId, senderId, body, DateTime.UtcNow);
        db.Messages.Add(message);
        await db.SaveChangesAsync();
        return message.Id;
    }

    protected async Task<Guid> SeedInviteAsync(Guid conversationId, Guid inviterId, Guid inviteeId)
    {
        using var scope = Factory.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var result = await mediator.Send(new CreateInviteCommand(conversationId, inviterId, inviteeId));
        return result.Value;
    }

    /// <summary>Moves an invite's deadline into the past — the state a pending invite is in once its time is up.</summary>
    protected async Task ExpireInviteAsync(Guid inviteId)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var invite = await db.Invites.SingleAsync(i => i.Id == inviteId);
        db.Entry(invite).Property(i => i.ExpiresAtUtc).CurrentValue = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }
}

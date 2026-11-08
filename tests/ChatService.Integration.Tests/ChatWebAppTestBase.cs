using System.Security.Claims;
using System.Text.Encodings.Web;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Application.Commands.CreateInvite;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// HTTP harness: boots the real chat Api (via <see cref="WebApplicationFactory{T}"/>)
/// against the shared Testcontainers PostgreSQL, replacing JWT Bearer with a lightweight
/// test scheme. Identity comes from request headers: <c>X-Test-Sub</c> (player id) and
/// <c>X-Test-Scope</c> (space-delimited scopes).
/// </summary>
public abstract class ChatWebAppTestBase
{
    protected WebApplicationFactory<Program> Factory { get; private set; } = null!;

    [OneTimeSetUp]
    public void BaseOneTimeSetUp()
    {
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Default", SharedTestInfrastructure.ConnectionString);
            builder.UseSetting("ConnectionStrings:redis", SharedTestInfrastructure.RedisConnectionString);
            // No broker here, and never the local one (a running Aspire stack has RabbitMQ on localhost: the test host
            // would join the dev service's exchanges and deliver its own outbox there).
            builder.UseSetting("RabbitMQ:Host", TestBroker.UnreachableHost);

            // No broker runs here, so the bus's connection retries are expected noise.
            builder.ConfigureLogging(logging => logging.AddPlatformTestLogging("MassTransit"));

            builder.ConfigureTestServices(services =>
            {
                services.AddAuthentication(ChatTestAuthHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, ChatTestAuthHandler>(ChatTestAuthHandler.SchemeName, _ => { });

                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultScheme = ChatTestAuthHandler.SchemeName;
                    options.DefaultAuthenticateScheme = ChatTestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = ChatTestAuthHandler.SchemeName;
                    options.DefaultForbidScheme = ChatTestAuthHandler.SchemeName;
                });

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

    protected HttpClient AsPlayer(Guid playerId)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Sub", playerId.ToString());
        return client;
    }

    protected HttpClient AsAdmin(Guid adminId)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Sub", adminId.ToString());
        client.DefaultRequestHeaders.Add("X-Test-Scope", "openid platform.admin");
        return client;
    }

    protected async Task<Guid> SeedConversationAsync(Guid participantA, Guid participantB)
    {
        using var scope = Factory.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var conversation = Conversation.Create(participantA, participantB);
        await repo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();
        return conversation.Id;
    }

    protected async Task<Guid> SeedMessageAsync(Guid conversationId, Guid senderId, string body)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var message = Message.Create(conversationId, senderId, body);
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

/// <summary>Test auth: builds a principal from X-Test-Sub / X-Test-Scope headers.</summary>
internal sealed class ChatTestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Sub", out var sub) || string.IsNullOrWhiteSpace(sub))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new("sub", sub.ToString()) };
        if (Request.Headers.TryGetValue("X-Test-Scope", out var scope) && !string.IsNullOrWhiteSpace(scope))
        {
            claims.Add(new Claim("scope", scope.ToString()));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}

using FluentValidation;
using Platform.Shared.Caching;
using Platform.Shared.Infrastructure;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Security;
using Platform.Shared.Web;
using Serilog;
using TurnBasedGame.ChatService.Api.Endpoints;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Infrastructure;
using TurnBasedGame.ChatService.Infrastructure.Data;

// A container's health check runs this program with --healthcheck: it asks the running process's /ready and exits
// before anything below starts.
if (await ReadinessProbe.RunIfAskedAsync(args) is { } exitCode)
{
    return exitCode;
}

LoggingExtensions.ConfigurePlatformBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // First: the deployment's environment (addresses, connection strings, secrets) is the last configuration layer,
    // and every registration below reads its settings when it is added.
    builder.UsePlatformEnvironmentFile();

    builder.UsePlatformSerilog();

    builder.Services.AddOpenApi(options => options.UsePlatformDocument(
        "Chat service",
        "Two players' conversations and their messages, and the invites to a game they make there; an admin's reading of " +
        "any conversation and the platform's messages to it.",
        new Dictionary<string, string>
        {
            [ChatEndpoints.ConversationsTag] = "A player's conversations with other players and their messages; an admin's " +
                "reading of any of them and the platform's messages posted there.",
            [ChatEndpoints.InvitesTag] = "Invites to a game, made in a conversation and answered by its other player."
        }));

    builder.Services.AddChatInfrastructure(builder.Configuration);
    builder.Services.AddChatMessaging(builder.Configuration);

    // Redis caches the immutable conversation participants (read-authz), best effort: with Redis down a read goes to
    // the database. Participants never change, so no command names a key to evict.
    builder.Services.AddPlatformRedisCache(builder.Configuration);

    // The `Auth` section (the identity provider, the audience) is required and checked at start.
    builder.Services.AddPlatformSecurity(builder.Configuration);

    builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(SendMessageCommand).Assembly));
    builder.Services.AddValidatorsFromAssembly(typeof(SendMessageCommand).Assembly);
    // The platform pipeline: Logging → Validation (the validators above) → SaveChanges.
    builder.Services.AddPlatformBehaviors();

    // The one platform JSON policy for every channel here — HTTP, the bus and the Redis cache. A central
    // override, if ever needed, goes here and nowhere else.
    builder.Services.AddPlatformJson();
    builder.Services.AddPlatformWeb();

    var app = builder.Build();

    app.UsePlatformRequestLogging();

    // The error middleware first, so a failure anywhere below (authentication, an endpoint) and every
    // bodyless error status answer with the platform problem body.
    app.UsePlatformWeb();

    // The API document and the page that reads it, where the deployment publishes them (Diagnostics:ApiDocument).
    app.MapPlatformOpenApi();

    app.UseAuthentication();
    app.UseAuthorization();
    app.MapChatEndpoints();
    app.MapPlatformVersion("chat-service");

    // Apply EF Core migrations under a PostgreSQL advisory lock, so instances starting together never migrate at once.
    app.ApplyMigrations<ChatDbContext>();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");

    // Rethrow so the process exits with a failure code: swallowed, a crash at startup would look like a
    // clean exit, and the orchestrator would not restart the service.
    throw;
}
finally
{
    Log.CloseAndFlush();
}

return 0;

/// <summary>
/// Exposed for integration tests (WebApplicationFactory).
/// </summary>
public partial class Program { }

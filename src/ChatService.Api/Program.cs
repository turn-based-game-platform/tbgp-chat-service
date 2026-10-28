using FluentValidation;
using Platform.Shared.Caching;
using Platform.Shared.Infrastructure;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Security;
using Platform.Shared.Web;
using Serilog;
using TurnBasedGame.ChatService.Api.Endpoints;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Application;
using TurnBasedGame.ChatService.Infrastructure;
using TurnBasedGame.ChatService.Infrastructure.Data;

LoggingExtensions.ConfigurePlatformBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.UsePlatformSerilog();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddPlatformOpenApi();

    builder.Services.AddChatInfrastructure(builder.Configuration);
    builder.Services.AddChatMessaging(builder.Configuration);

    // Shared Redis for caching immutable conversation participants (read-authz). No
    // eviction needed (participants never change), so no cache-invalidation behavior.
    builder.Services.AddPlatformRedis(builder.Configuration);

    builder.Services.AddPlatformSecurity(
        builder.Configuration["Auth:Authority"] ?? "http://localhost:5100",
        builder.Configuration["Auth:Audience"] ?? "turn-based-game-platform",
        builder.Configuration.GetValue<bool>("Auth:RequireHttpsMetadata"));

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

    if (app.Environment.IsDevelopment())
    {
        app.UsePlatformSwagger();
    }

    app.UseAuthentication();
    app.UseAuthorization();
    app.MapChatEndpoints();
    app.MapPlatformVersion("chat-service");

    // Apply EF Core migrations with a PostgreSQL advisory lock (blueprint §8.5).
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

/// <summary>
/// Exposed for integration tests (WebApplicationFactory).
/// </summary>
public partial class Program { }

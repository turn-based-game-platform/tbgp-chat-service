using FluentValidation;
using MediatR;
using Platform.Shared.Infrastructure;
using Platform.Shared.Web;
using Serilog;
using Serilog.Events;
using TurnBasedGame.ChatService.Api.Endpoints;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Application;
using TurnBasedGame.ChatService.Application.Validation;
using TurnBasedGame.ChatService.Infrastructure;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddPlatformOpenApi();

    var connectionString = builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Connection string 'Default' is required.");

    builder.Services.AddChatInfrastructure(connectionString);

    builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(SendMessageCommand).Assembly));
    builder.Services.AddValidatorsFromAssembly(typeof(SendMessageCommand).Assembly);
    // Platform behaviors first (Logging wraps SaveChanges), then service ValidationBehavior.
    builder.Services.AddPlatformBehaviors();
    builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

    builder.Services.AddPlatformWeb();

    var app = builder.Build();

    if (app.Environment.IsDevelopment())
        app.UsePlatformSwagger();

    app.UseAuthentication();
    app.UseAuthorization();
    app.MapChatEndpoints();
    app.UsePlatformWeb();
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
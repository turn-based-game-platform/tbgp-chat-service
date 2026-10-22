using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Contracts.ChatService;
using Platform.Shared.Messaging;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configures MassTransit with RabbitMQ and the EF Core transactional outbox
    /// (Bus Outbox). Producer-only service — publishes message/invite/broadcast events
    /// via <c>IPublishEndpoint</c> (routed by message type through the exchange).
    /// </summary>
    public static IServiceCollection AddChatMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rabbitMqHost = configuration["RabbitMQ:Host"] ?? "localhost";

        services.AddPlatformMassTransit<ChatDbContext>(rabbitMqHost);

        return services;
    }
}

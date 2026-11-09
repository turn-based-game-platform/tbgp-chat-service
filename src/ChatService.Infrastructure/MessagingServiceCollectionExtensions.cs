using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TurnBasedGame.Contracts.ChatService;
using Platform.Shared.Messaging;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configures MassTransit with RabbitMQ and the EF Core transactional outbox
    /// (Bus Outbox). Producer-only service — publishes message/invite/broadcast events
    /// via <c>IPublishEndpoint</c> (routed by message type through the exchange). The broker is
    /// <c>RabbitMQ:Host</c>, required.
    /// </summary>
    public static IServiceCollection AddChatMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPlatformMassTransit<ChatDbContext>(configuration);

        return services;
    }
}

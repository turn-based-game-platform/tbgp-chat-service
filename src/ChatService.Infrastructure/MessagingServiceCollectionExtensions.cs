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
    /// Configures MassTransit with the EF Core transactional outbox (Bus Outbox) and
    /// a Kafka rider with 7 producers (message sent, invite lifecycle, system broadcast).
    /// </summary>
    public static IServiceCollection AddChatMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var kafkaBootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

        services.AddPlatformMassTransit<ChatDbContext>(
            kafkaBootstrapServers,
            "chat-service",
            rider =>
            {
                rider.AddProducer<MessageSentEvent>("chat-service.message-sent");
                rider.AddProducer<InviteCreatedEvent>("chat-service.invite-created");
                rider.AddProducer<InviteAcceptedEvent>("chat-service.invite-accepted");
                rider.AddProducer<InviteDeclinedEvent>("chat-service.invite-declined");
                rider.AddProducer<InviteCancelledEvent>("chat-service.invite-cancelled");
                rider.AddProducer<InviteExpiredEvent>("chat-service.invite-expired");
                rider.AddProducer<SystemBroadcastSentEvent>("chat-service.system-broadcast-sent");
            });

        return services;
    }
}
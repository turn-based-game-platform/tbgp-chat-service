using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Infrastructure;
using Platform.Shared.Infrastructure.Persistence;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;
using TurnBasedGame.ChatService.Infrastructure.Messaging;
using TurnBasedGame.ChatService.Infrastructure.Persistence;
using TurnBasedGame.ChatService.Infrastructure.Repositories;

namespace TurnBasedGame.ChatService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddChatInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is required.");

        services.AddPlatformDbContext<ChatDbContext>(connectionString);
        services.AddPlatformInfrastructure();
        services.AddScoped<IDomainEventMapper, ChatDomainEventMapper>();
        services.AddScoped<IStateHistoryWriter, InviteStateHistoryWriter>();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IInviteRepository, InviteRepository>();
        return services;
    }
}

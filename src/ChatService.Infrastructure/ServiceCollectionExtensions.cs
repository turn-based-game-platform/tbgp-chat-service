using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Shared.Infrastructure;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;
using TurnBasedGame.ChatService.Infrastructure.Repositories;

namespace TurnBasedGame.ChatService.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddChatInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ChatDbContext>(options => options.UseNpgsql(connectionString));
        services.AddPlatformInfrastructure();
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IInviteRepository, InviteRepository>();
        return services;
    }
}
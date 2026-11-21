using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Platform.Shared.Infrastructure.Persistence;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure;

/// <summary>
/// Design-time factory for <see cref="ChatDbContext"/>, used by `dotnet ef` to
/// generate migrations without running the application — with the platform's Npgsql configuration (the snake_case
/// names), as at run time.
/// </summary>
public sealed class ChatDbContextFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    public ChatDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UsePlatformNpgsql("Host=localhost;Port=5432;Database=chat_service;Username=chat_service_user;Password=dev")
            .Options;

        return new ChatDbContext(options);
    }
}

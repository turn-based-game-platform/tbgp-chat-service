using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure;

/// <summary>
/// Design-time factory for <see cref="ChatDbContext"/>, used by `dotnet ef` to
/// generate migrations without running the application.
/// </summary>
public sealed class ChatDbContextFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    public ChatDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=chat_service;Username=chat_service_user;Password=dev")
            .Options;

        return new ChatDbContext(options);
    }
}

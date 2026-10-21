using MassTransit;
using Microsoft.EntityFrameworkCore;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Infrastructure.Data;

public sealed class ChatDbContext : DbContext
{
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Invite> Invites => Set<Invite>();
    public DbSet<InviteStatusHistory> InviteStatusHistory => Set<InviteStatusHistory>();

    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ChatDbContext).Assembly);
        builder.AddTransactionalOutboxEntities();
    }
}

using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Infrastructure;
using Platform.Shared.Kernel.Abstractions;
using TurnBasedGame.ChatService.Application.Commands.CreateInvite;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Optimistic concurrency (PostgreSQL xmin): two contexts load the same pending invite
/// and both transition it; the second SaveChanges must fail because the row version moved.
/// </summary>
[TestFixture]
public sealed class ConcurrencyTests
{
    private ServiceProvider _provider = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = SharedTestInfrastructure.ConnectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddChatInfrastructure(configuration);
        services.AddScoped<ICurrentUserProvider, TestCurrentUserProvider>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateInviteCommand).Assembly));
        services.AddPlatformBehaviors();

        _provider = services.BuildServiceProvider();

        using var scope = _provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        await db.Database.MigrateAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_provider is not null)
        {
            await _provider.DisposeAsync();
        }
    }

    [Test]
    public async Task ConcurrentInviteTransitions_SecondSaveThrowsConcurrency()
    {
        var inviter = Guid.CreateVersion7();
        var invitee = Guid.CreateVersion7();
        Guid inviteId;

        using (var seedScope = _provider.CreateScope())
        {
            var convRepo = seedScope.ServiceProvider.GetRequiredService<IConversationRepository>();
            var db = seedScope.ServiceProvider.GetRequiredService<ChatDbContext>();
            var mediator = seedScope.ServiceProvider.GetRequiredService<IMediator>();

            var conversation = Conversation.Create(inviter, invitee, DateTime.UtcNow);
            await convRepo.AddAsync(conversation, CancellationToken.None);
            await db.SaveChangesAsync();

            var created = await mediator.Send(new CreateInviteCommand(conversation.Id, inviter, invitee));
            inviteId = created.Value;
        }

        using var scopeA = _provider.CreateScope();
        using var scopeB = _provider.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<ChatDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<ChatDbContext>();
        var inviteA = await scopeA.ServiceProvider.GetRequiredService<IInviteRepository>().GetByIdAsync(inviteId);
        var inviteB = await scopeB.ServiceProvider.GetRequiredService<IInviteRepository>().GetByIdAsync(inviteId);

        // A accepts and commits — the row's xmin advances.
        inviteA!.Accept(invitee, DateTime.UtcNow);
        await dbA.SaveChangesAsync();

        // B cancels on its now-stale snapshot — the xmin concurrency token check must fail.
        inviteB!.Cancel(inviter, DateTime.UtcNow);
        var act = async () => await dbB.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }
}

using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Infrastructure;
using Platform.Shared.Kernel.Abstractions;
using Testcontainers.PostgreSql;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Application.Queries.GetConversations;
using TurnBasedGame.ChatService.Application.Queries.GetMessages;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Verifies the read path (queries) against a real PostgreSQL: a player sends messages
/// and then reads them back via GetMessages/GetConversations — the "player receives
/// messages" scenario at the persistence layer.
/// </summary>
[TestFixture]
public sealed class ChatQueryTests
{
    private PostgreSqlContainer _container = null!;
    private ServiceProvider _provider = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _container = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("chat_service")
            .WithUsername("chat_service_user")
            .WithPassword("test")
            .Build();

        await _container.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = _container.GetConnectionString()
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddChatInfrastructure(configuration);
        services.AddScoped<ICurrentUserProvider, TestCurrentUserProvider>();
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(SendMessageCommand).Assembly));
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
            await _provider.DisposeAsync();
        if (_container is not null)
            await _container.DisposeAsync();
    }

    [Test]
    public async Task SendMessage_ThenGetMessages_ShouldReturnMessage()
    {
        using var scope = _provider.CreateScope();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var conversation = Conversation.Create(alice, bob);
        await conversationRepo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        // Alice sends two messages.
        await mediator.Send(new SendMessageCommand(conversation.Id, alice, "First message"));
        await mediator.Send(new SendMessageCommand(conversation.Id, alice, "Second message"));
        await db.SaveChangesAsync();

        // Bob reads the conversation history.
        var (items, totalCount) = await mediator.Send(new GetMessagesQuery(conversation.Id, 1, 10));

        totalCount.Should().Be(2);
        items.Should().HaveCount(2);
        items.Select(m => m.Body).Should().Contain(new[] { "First message", "Second message" });
        items.Should().OnlyContain(m => m.SenderId == alice);
    }

    [Test]
    public async Task GetConversations_ShouldReturnOnlyParticipantConversations()
    {
        using var scope = _provider.CreateScope();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var carol = Guid.CreateVersion7();

        var ab = Conversation.Create(alice, bob);
        var ac = Conversation.Create(alice, carol);
        await conversationRepo.AddAsync(ab, CancellationToken.None);
        await conversationRepo.AddAsync(ac, CancellationToken.None);
        await db.SaveChangesAsync();

        // Alice sees both conversations; Bob sees only one.
        var aliceConversations = await mediator.Send(new GetConversationsQuery(alice));
        aliceConversations.Should().HaveCount(2);

        var bobConversations = await mediator.Send(new GetConversationsQuery(bob));
        bobConversations.Should().ContainSingle();
        bobConversations[0].Id.Should().Be(ab.Id);
    }
}
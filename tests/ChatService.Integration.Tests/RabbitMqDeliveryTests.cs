using System.Collections.Concurrent;
using FluentAssertions;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using Platform.Shared.Contracts.ChatService;
using Platform.Shared.Infrastructure;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Messaging;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Golden delivery test: proves the full Outbox → RabbitMQ chain works against a real
/// broker. SendMessageCommand raises MessageSentDomainEvent → DomainEventDispatcherInterceptor
/// → Bus Outbox table → BusOutboxDeliveryService → RabbitMQ → test consumer.
/// </summary>
[TestFixture]
public sealed class RabbitMqDeliveryTests
{
    private PostgreSqlContainer _postgres = null!;
    private RabbitMqContainer _rabbitMq = null!;
    private IHost _host = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _postgres = new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("chat_service")
            .WithUsername("chat_service_user")
            .WithPassword("test")
            .Build();

        _rabbitMq = new RabbitMqBuilder()
            .WithImage("rabbitmq:3-management")
            .Build();

        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());

        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = _postgres.GetConnectionString(),
            ["RabbitMQ:Host"] = _rabbitMq.GetConnectionString()
        });

        builder.Services.AddChatInfrastructure(builder.Configuration);
        builder.Services.AddPlatformMassTransit<ChatDbContext>(
            _rabbitMq.GetConnectionString(),
            cfg => cfg.AddConsumer<TestMessageConsumer>());
        builder.Services.AddScoped<ICurrentUserProvider, TestCurrentUserProvider>();
        builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(SendMessageCommand).Assembly));
        builder.Services.AddPlatformBehaviors();

        _host = builder.Build();

        // Create the schema (including outbox tables) before the bus starts polling.
        using (var scope = _host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
            await db.Database.MigrateAsync();
        }

        await _host.StartAsync();
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        if (_postgres is not null)
            await _postgres.DisposeAsync();

        if (_rabbitMq is not null)
            await _rabbitMq.DisposeAsync();
    }

    [Test]
    public async Task SendMessage_ShouldDeliverEvent_ToRabbitMq()
    {
        while (TestMessageConsumer.Received.TryDequeue(out _))
        {
        }

        using var scope = _host.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var conversation = Conversation.Create(alice, bob);
        await repo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        var result = await mediator.Send(new SendMessageCommand(conversation.Id, alice, "Hello Bob!"));

        result.IsSuccess.Should().BeTrue();

        var received = await WaitForMessageAsync(conversation.Id, TimeSpan.FromSeconds(30));

        received.Should().NotBeNull("the outbox should deliver the event to RabbitMQ and the consumer should receive it");
        received!.RecipientId.Should().Be(bob);
        received.SenderId.Should().Be(alice);
        received.BodyPreview.Should().Be("Hello Bob!");
    }

    private static async Task<MessageSentEvent?> WaitForMessageAsync(Guid conversationId, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            var message = TestMessageConsumer.Received.FirstOrDefault(m => m.ConversationId == conversationId);
            if (message is not null)
                return message;

            await Task.Delay(200);
        }

        return null;
    }
}

/// <summary>Captures MessageSentEvent delivered from RabbitMQ.</summary>
public sealed class TestMessageConsumer : IConsumer<MessageSentEvent>
{
    public static readonly ConcurrentQueue<MessageSentEvent> Received = new();

    public Task Consume(ConsumeContext<MessageSentEvent> context)
    {
        Received.Enqueue(context.Message);
        return Task.CompletedTask;
    }
}

/// <summary>Test stub for the audit interceptor's current-user dependency.</summary>
internal sealed class TestCurrentUserProvider : ICurrentUserProvider
{
    public string? CurrentUserId => null;
}
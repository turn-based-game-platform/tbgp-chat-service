using System.Collections.Concurrent;
using System.Diagnostics;
using FluentAssertions;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NUnit.Framework;
using TurnBasedGame.Contracts.ChatService;
using Platform.Shared.Infrastructure;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Messaging;
using Platform.Shared.Testing;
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
    private RabbitMqContainer _rabbitMq = null!;
    private IHost _host = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        _rabbitMq = new RabbitMqBuilder(TestImages.RabbitMq)
            .Build();

        await _rabbitMq.StartAsync();

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.AddPlatformTestLogging();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = SharedTestInfrastructure.ConnectionString,
            ["RabbitMQ:Host"] = _rabbitMq.GetConnectionString()
        });

        builder.Services.AddChatInfrastructure(builder.Configuration);
        builder.Services.AddPlatformMassTransit<ChatDbContext>(
            builder.Configuration,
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

        if (_rabbitMq is not null)
        {
            await _rabbitMq.DisposeAsync();
        }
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

        var conversation = Conversation.Create(alice, bob, DateTime.UtcNow);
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

    [Test]
    public async Task SendMessage_ShouldCarryTheRequestTraceThroughTheOutboxToTheConsumer()
    {
        TestLog.Arrange("a conversation, and an incoming request's activity as the process's web tracing records it");
        using var scope = _host.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), DateTime.UtcNow);
        await repo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        // The bus carries the trace of recorded work only; this host has no web half to record the request, so its
        // activity is marked recorded here, as the service's web tracing marks a request's.
        using var request = new Activity("incoming-request").SetIdFormat(ActivityIdFormat.W3C);
        request.ActivityTraceFlags = ActivityTraceFlags.Recorded;
        request.Start();

        TestLog.Act("send a message: the event goes to the outbox table and is delivered later, in the background");
        (await mediator.Send(new SendMessageCommand(conversation.Id, alice, "Traced"))).IsSuccess.Should().BeTrue();

        TestLog.Assert("the event envelope and the consumer both carry the request's trace id");
        var received = await WaitForMessageAsync(conversation.Id, TimeSpan.FromSeconds(30));
        received.Should().NotBeNull();
        received!.TraceId.Should().Be(request.TraceId.ToString());
        TestMessageConsumer.ConsumerTraceIds[conversation.Id].Should().Be(request.TraceId.ToString(),
            "the background outbox delivery must keep the trace of the request that published the event");
    }

    private static async Task<MessageSentEvent?> WaitForMessageAsync(Guid conversationId, TimeSpan timeout)
    {
        MessageSentEvent? message = null;
        await Eventually.TrueAsync(
            () => (message = TestMessageConsumer.Received.FirstOrDefault(m => m.ConversationId == conversationId)) is not null,
            timeout);
        return message;
    }
}

/// <summary>Captures MessageSentEvent delivered from RabbitMQ.</summary>
public sealed class TestMessageConsumer : IConsumer<MessageSentEvent>
{
    public static readonly ConcurrentQueue<MessageSentEvent> Received = new();

    /// <summary>The trace the consumer ran under, by conversation.</summary>
    public static readonly ConcurrentDictionary<Guid, string> ConsumerTraceIds = new();

    public Task Consume(ConsumeContext<MessageSentEvent> context)
    {
        ConsumerTraceIds[context.Message.ConversationId] = Activity.Current?.TraceId.ToString() ?? string.Empty;
        Received.Enqueue(context.Message);
        return Task.CompletedTask;
    }
}

/// <summary>Test stub for the audit interceptor's current-user dependency.</summary>
internal sealed class TestCurrentUserProvider : ICurrentUserProvider
{
    public string? CurrentUserId => null;
}

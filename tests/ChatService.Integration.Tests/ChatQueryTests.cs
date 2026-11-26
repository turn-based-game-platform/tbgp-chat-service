using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Caching;
using Platform.Shared.Infrastructure;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Kernel.Paging;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Application.Commands.DeleteMessage;
using TurnBasedGame.ChatService.Application.Commands.SendMessage;
using TurnBasedGame.ChatService.Application.Queries.GetAdminConversationMessages;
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
    private ServiceProvider _provider = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = SharedTestInfrastructure.ConnectionString,
                ["ConnectionStrings:redis"] = SharedTestInfrastructure.RedisConnectionString
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddChatInfrastructure(configuration);
        services.AddPlatformRedisCache(configuration);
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
        {
            await _provider.DisposeAsync();
        }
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

        var conversation = Conversation.Create(alice, bob, DateTime.UtcNow);
        await conversationRepo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        // Alice sends two messages.
        await mediator.Send(new SendMessageCommand(conversation.Id, alice, "First message"));
        await mediator.Send(new SendMessageCommand(conversation.Id, alice, "Second message"));
        await db.SaveChangesAsync();

        // Bob reads the conversation history.
        var result = await mediator.Send(new GetMessagesQuery(conversation.Id, bob, new CursorPageRequest(10)));
        result.Should().NotBeNull();

        result!.Items.Select(m => m.Body).Should().BeEquivalentTo("First message", "Second message");
        // Newest first, by id: ids made in the same millisecond are ordered by their random part.
        result.Items.Select(m => m.Id).Should().BeInDescendingOrder();
        result.Items.Should().OnlyContain(m => m.SenderId == alice);
        result.HasMore.Should().BeFalse();
    }

    [Test]
    public async Task GetConversations_ShouldReturnOnlyParticipantConversations()
    {
        TestLog.Arrange("Alice in two conversations — one with Bob, one with Carol");
        using var scope = _provider.CreateScope();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var carol = Guid.CreateVersion7();

        var ab = Conversation.Create(alice, bob, DateTime.UtcNow);
        var ac = Conversation.Create(alice, carol, DateTime.UtcNow);
        await conversationRepo.AddAsync(ab, CancellationToken.None);
        await conversationRepo.AddAsync(ac, CancellationToken.None);
        await db.SaveChangesAsync();

        TestLog.Act("Alice and Bob each list their conversations");
        var aliceConversations = await mediator.Send(new GetConversationsQuery(alice));
        var bobConversations = await mediator.Send(new GetConversationsQuery(bob));

        TestLog.Assert("each sees only their own — Alice both, Bob only the shared one");
        aliceConversations.Should().HaveCount(2);
        bobConversations.Should().ContainSingle();
        bobConversations[0].Id.Should().Be(ab.Id);
    }

    [Test]
    public async Task DeleteMessage_HidesFromPlayers_ButAdminStillSeesItFlagged()
    {
        TestLog.Arrange("a conversation with two messages from Alice");
        using var scope = _provider.CreateScope();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, bob, DateTime.UtcNow);
        await conversationRepo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        await mediator.Send(new SendMessageCommand(conversation.Id, alice, "keep me"));
        await mediator.Send(new SendMessageCommand(conversation.Id, alice, "delete me"));
        var before = await mediator.Send(new GetMessagesQuery(conversation.Id, alice, new CursorPageRequest(10)));
        var target = before!.Items.Single(m => m.Body == "delete me");

        TestLog.Act("the sender deletes one message");
        await mediator.Send(new DeleteMessageCommand(conversation.Id, target.Id, alice));

        TestLog.Assert("players no longer see it; admin monitoring still does, flagged deleted");
        var playerView = await mediator.Send(new GetMessagesQuery(conversation.Id, bob, new CursorPageRequest(10)));
        playerView!.Items.Should().ContainSingle().Which.Body.Should().Be("keep me");

        var adminView = await mediator.Send(new GetAdminConversationMessagesQuery(conversation.Id, new CursorPageRequest(10)));
        adminView.Items.Should().HaveCount(2).And.Contain(m => m.Id == target.Id && m.IsDeleted);
    }
}

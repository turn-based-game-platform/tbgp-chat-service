using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Infrastructure;
using Platform.Shared.Kernel.Abstractions;
using Platform.Shared.Testing;
using TurnBasedGame.ChatService.Application.Commands.CreateInvite;
using TurnBasedGame.ChatService.Application.Commands.StartConversation;
using TurnBasedGame.ChatService.Application.Queries.GetInvite;
using TurnBasedGame.ChatService.Application.Queries.GetMyInvites;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Verifies the conversation/invite lifecycle commands and queries against a real
/// PostgreSQL: start conversation (get-or-create), create invite (returns id), read
/// invite by id, list my invites, and self-invite/self-conversation rejection.
/// </summary>
[TestFixture]
public sealed class ConversationInviteTests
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
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(StartConversationCommand).Assembly));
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
    public async Task StartConversation_ShouldCreateConversation()
    {
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var result = await mediator.Send(new StartConversationCommand(alice, bob));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Test]
    public async Task StartConversation_ShouldReturnExistingConversation()
    {
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var first = await mediator.Send(new StartConversationCommand(alice, bob));
        var second = await mediator.Send(new StartConversationCommand(bob, alice));

        second.IsSuccess.Should().BeTrue();
        second.Value.Should().Be(first.Value);
    }

    [Test]
    public async Task StartConversation_WithSelf_ShouldFail()
    {
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var alice = Guid.CreateVersion7();

        var result = await mediator.Send(new StartConversationCommand(alice, alice));

        result.IsFailure.Should().BeTrue();
        result.Errors.Should().Contain(e => e.Code == "Conversation.SelfConversation");
    }

    [Test]
    public async Task CreateInvite_ShouldReturnInviteId()
    {
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var conversation = Conversation.Create(alice, bob, DateTime.UtcNow);
        await conversationRepo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        var result = await mediator.Send(new CreateInviteCommand(conversation.Id, alice, bob));

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeEmpty();
    }

    [Test]
    public async Task CreateInvite_WithSelf_ShouldFail()
    {
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var conversation = Conversation.Create(alice, bob, DateTime.UtcNow);
        await conversationRepo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        var result = await mediator.Send(new CreateInviteCommand(conversation.Id, alice, alice));

        result.IsFailure.Should().BeTrue();
        result.Errors.Should().Contain(e => e.Code == "Invite.SelfInvite");
    }

    [Test]
    public async Task GetInvite_ShouldReturnInvite()
    {
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();

        var conversation = Conversation.Create(alice, bob, DateTime.UtcNow);
        await conversationRepo.AddAsync(conversation, CancellationToken.None);
        await db.SaveChangesAsync();

        var created = await mediator.Send(new CreateInviteCommand(conversation.Id, alice, bob));

        // Read in a scope of its own: the creating scope still tracks the invite and would return it without the database.
        using var readScope = _provider.CreateScope();
        var invite = (await readScope.ServiceProvider.GetRequiredService<IMediator>().Send(new GetInviteQuery(created.Value, alice))).Value;

        invite.Id.Should().Be(created.Value);
        invite.InviterId.Should().Be(alice);
        invite.InviteeId.Should().Be(bob);
    }

    [Test]
    public async Task GetMyInvites_ShouldReturnInvitesForPlayer()
    {
        TestLog.Arrange("Alice invites Bob and Carol, one from each of two conversations");
        using var scope = _provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var conversationRepo = scope.ServiceProvider.GetRequiredService<IConversationRepository>();
        var db = scope.ServiceProvider.GetRequiredService<ChatDbContext>();

        var alice = Guid.CreateVersion7();
        var bob = Guid.CreateVersion7();
        var carol = Guid.CreateVersion7();

        var ab = Conversation.Create(alice, bob, DateTime.UtcNow);
        var ac = Conversation.Create(alice, carol, DateTime.UtcNow);
        await conversationRepo.AddAsync(ab, CancellationToken.None);
        await conversationRepo.AddAsync(ac, CancellationToken.None);
        await db.SaveChangesAsync();

        await mediator.Send(new CreateInviteCommand(ab.Id, alice, bob));
        await mediator.Send(new CreateInviteCommand(ac.Id, alice, carol));

        TestLog.Act("Alice and Bob each list the invites they are party to");
        var aliceInvites = await mediator.Send(new GetMyInvitesQuery(alice));
        var bobInvites = await mediator.Send(new GetMyInvitesQuery(bob));

        TestLog.Assert("Alice is party to both; Bob only to his");
        aliceInvites.Should().HaveCount(2);
        bobInvites.Should().ContainSingle();
        bobInvites[0].InviterId.Should().Be(alice);
    }
}

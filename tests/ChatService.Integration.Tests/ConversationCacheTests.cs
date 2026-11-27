using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using Platform.Shared.Caching;
using Platform.Shared.Kernel.Paging;
using TurnBasedGame.ChatService.Application.Queries.GetMessages;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Errors;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Cache POLICY tests for the conversation-participants cache, at the handler level with fake repositories and the
/// service's own cache on the test run's Redis: the participants are cached after the first read (immutable → no
/// second database hit), a conversation that does not exist is not, and authorization still runs on the cached data
/// (non-participant → null).
/// </summary>
[TestFixture]
public sealed class ConversationCacheTests : ChatWebAppTestBase
{
    private IPlatformCache Cache => Factory.Services.GetRequiredService<IPlatformCache>();

    [Test]
    public async Task GetMessages_second_read_reuses_cached_participants()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), DateTime.UtcNow);
        var convRepo = new CountingConversationRepository(conversation);
        var handler = new GetMessagesQueryHandler(new EmptyMessageRepository(), convRepo, Cache);

        await handler.Handle(new GetMessagesQuery(conversation.Id, alice, new CursorPageRequest()), default);
        await handler.Handle(new GetMessagesQuery(conversation.Id, alice, new CursorPageRequest()), default);

        convRepo.GetByIdCalls.Should().Be(1, "participants are immutable and cached after the first read");
    }

    [Test]
    public async Task GetMessages_of_a_missing_conversation_is_not_cached()
    {
        var conversation = Conversation.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), DateTime.UtcNow);
        var convRepo = new CountingConversationRepository(conversation);
        var handler = new GetMessagesQueryHandler(new EmptyMessageRepository(), convRepo, Cache);
        var missing = Guid.CreateVersion7();

        await handler.Handle(new GetMessagesQuery(missing, conversation.ParticipantAId, new CursorPageRequest()), default);
        var again = await handler.Handle(new GetMessagesQuery(missing, conversation.ParticipantAId, new CursorPageRequest()), default);

        again.IsSuccess.Should().BeFalse();
        convRepo.GetByIdCalls.Should().Be(2, "a conversation the database does not have is asked for again");
    }

    [Test]
    public async Task GetMessages_non_participant_gets_null_even_when_cached()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7(), DateTime.UtcNow);
        var handler = new GetMessagesQueryHandler(
            new EmptyMessageRepository(), new CountingConversationRepository(conversation), Cache);

        await handler.Handle(new GetMessagesQuery(conversation.Id, alice, new CursorPageRequest()), default);    // participant → caches
        var stranger = await handler.Handle(new GetMessagesQuery(conversation.Id, Guid.CreateVersion7(), new CursorPageRequest()), default);

        stranger.Errors.Should().ContainSingle(e => e.Code == DomainErrors.Conversation.NotFoundCode,
            "a non-participant must get 404 even when the conversation is cached");
    }

    private sealed class CountingConversationRepository(Conversation conversation) : IConversationRepository
    {
        public int GetByIdCalls { get; private set; }

        public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            GetByIdCalls++;
            return Task.FromResult(conversation.Id == id ? conversation : null);
        }

        public Task<List<Conversation>> GetByParticipantIdAsync(Guid playerId, CancellationToken ct = default)
            => Task.FromResult(new List<Conversation> { conversation });

        public Task<Conversation?> GetByParticipantsAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default)
            => Task.FromResult<Conversation?>(conversation);

        public Task LockPairAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default) => Task.CompletedTask;

        public Task<Conversation?> GetWithMessageAsync(Guid conversationId, Guid messageId, CancellationToken ct = default)
            => Task.FromResult(conversation.Id == conversationId ? conversation : null);

        public Task AddAsync(Conversation toAdd, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class EmptyMessageRepository : IMessageRepository
    {
        public Task<CursorPage<Message>> GetPageAsync(Guid conversationId, CursorPageRequest page, CancellationToken ct = default)
            => Task.FromResult(new CursorPage<Message>([], null, false));

        public Task<CursorPage<Message>> GetPageIncludingDeletedAsync(Guid conversationId, CursorPageRequest page, CancellationToken ct = default)
            => Task.FromResult(new CursorPage<Message>([], null, false));
    }
}

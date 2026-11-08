using FluentAssertions;
using NUnit.Framework;
using TurnBasedGame.ChatService.Application.Queries.GetMessages;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;

namespace TurnBasedGame.ChatService.Integration.Tests;

/// <summary>
/// Cache POLICY tests for the conversation-participants cache, at the handler level with
/// fake repositories and an in-memory cache (no container). Verifies the participants are
/// cached after the first read (immutable → no second DB hit) and that authorization
/// still runs on the cached data (non-participant → null).
/// </summary>
[TestFixture]
public sealed class ConversationCacheTests
{
    [Test]
    public async Task GetMessages_second_read_reuses_cached_participants()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7());
        var convRepo = new CountingConversationRepository(conversation);
        var handler = new GetMessagesQueryHandler(new EmptyMessageRepository(), convRepo, new InMemoryPlatformCache());

        await handler.Handle(new GetMessagesQuery(conversation.Id, alice, 1, 20), default);
        await handler.Handle(new GetMessagesQuery(conversation.Id, alice, 1, 20), default);

        convRepo.GetByIdCalls.Should().Be(1, "participants are immutable and cached after the first read");
    }

    [Test]
    public async Task GetMessages_non_participant_gets_null_even_when_cached()
    {
        var alice = Guid.CreateVersion7();
        var conversation = Conversation.Create(alice, Guid.CreateVersion7());
        var handler = new GetMessagesQueryHandler(
            new EmptyMessageRepository(), new CountingConversationRepository(conversation), new InMemoryPlatformCache());

        await handler.Handle(new GetMessagesQuery(conversation.Id, alice, 1, 20), default);              // participant → caches
        var stranger = await handler.Handle(new GetMessagesQuery(conversation.Id, Guid.CreateVersion7(), 1, 20), default);

        stranger.Should().BeNull("a non-participant must get 404 even when the conversation is cached");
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
        public Task<List<Message>> GetByConversationIdAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default)
            => Task.FromResult(new List<Message>());

        public Task<int> CountByConversationIdAsync(Guid conversationId, CancellationToken ct = default)
            => Task.FromResult(0);

        public Task<List<Message>> GetByConversationIdIncludingDeletedAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default)
            => Task.FromResult(new List<Message>());

        public Task<int> CountByConversationIdIncludingDeletedAsync(Guid conversationId, CancellationToken ct = default)
            => Task.FromResult(0);
    }
}

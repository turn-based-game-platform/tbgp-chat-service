using Microsoft.EntityFrameworkCore;
using Platform.Shared.Infrastructure.Persistence;
using Platform.Shared.Kernel.Paging;
using TurnBasedGame.ChatService.Domain.Entities;
using TurnBasedGame.ChatService.Domain.Repositories;
using TurnBasedGame.ChatService.Infrastructure.Data;

namespace TurnBasedGame.ChatService.Infrastructure.Repositories;

public sealed class ConversationRepository(ChatDbContext context) : IConversationRepository
{
    public async Task<Conversation?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await context.Conversations.FindAsync([id], ct);

    public async Task<List<Conversation>> GetByParticipantIdAsync(Guid playerId, CancellationToken ct = default)
        => await context.Conversations
            .AsNoTracking()
            .Where(c => c.ParticipantAId == playerId || c.ParticipantBId == playerId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task<Conversation?> GetByParticipantsAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default)
    {
        // One equality on the pair's unique index: the pair is stored in one order.
        var (first, second) = Conversation.OrderPair(playerAId, playerBId);
        return await context.Conversations.FirstOrDefaultAsync(
            c => c.ParticipantAId == first && c.ParticipantBId == second, ct);
    }

    public Task LockPairAsync(Guid playerAId, Guid playerBId, CancellationToken ct = default)
    {
        var (first, second) = Conversation.OrderPair(playerAId, playerBId);
        return context.Database.LockForTransactionAsync($"chat:pair:{first}:{second}", ct);
    }

    public async Task<Conversation?> GetWithMessageAsync(Guid conversationId, Guid messageId, CancellationToken ct = default)
        => await context.Conversations
            .IgnoreQueryFilters()
            .Include(c => c.Messages.Where(m => m.Id == messageId))
            .FirstOrDefaultAsync(c => c.Id == conversationId, ct);

    public async Task AddAsync(Conversation conversation, CancellationToken ct = default)
        => await context.Conversations.AddAsync(conversation, ct);
}

public sealed class MessageRepository(ChatDbContext context) : IMessageRepository
{
    public Task<CursorPage<Message>> GetPageAsync(Guid conversationId, CursorPageRequest page, CancellationToken ct = default)
        => ChatListQueries.MessageFeed(context, conversationId, includeDeleted: false)
            .ToCursorPageAsync(ChatListQueries.Messages, page, ct);

    public Task<CursorPage<Message>> GetPageIncludingDeletedAsync(Guid conversationId, CursorPageRequest page, CancellationToken ct = default)
        => ChatListQueries.MessageFeed(context, conversationId, includeDeleted: true)
            .ToCursorPageAsync(ChatListQueries.Messages, page, ct);
}

public sealed class InviteRepository(ChatDbContext context, TimeProvider clock) : IInviteRepository
{
    public async Task<Invite?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await context.Invites.FindAsync([id], ct);

    public async Task<Invite?> GetPendingByConversationAsync(Guid conversationId, CancellationToken ct = default)
        => await context.Invites.FirstOrDefaultAsync(
            i => i.ConversationId == conversationId && i.Status == InviteStatus.Pending, ct);

    public Task LockInvitesAsync(Guid conversationId, CancellationToken ct = default)
        => context.Database.LockForTransactionAsync($"chat:invites:{conversationId}", ct);

    public async Task<List<Invite>> GetActiveByPlayerIdAsync(Guid playerId, int limit, CancellationToken ct = default)
        => await ChatListQueries.ActiveInvites(context, playerId, clock.GetUtcNow().UtcDateTime, limit).ToListAsync(ct);

    public async Task AddAsync(Invite invite, CancellationToken ct = default)
        => await context.Invites.AddAsync(invite, ct);
}

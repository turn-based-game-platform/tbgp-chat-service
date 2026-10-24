using Microsoft.EntityFrameworkCore;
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
        => await context.Conversations.FirstOrDefaultAsync(
            c => (c.ParticipantAId == playerAId && c.ParticipantBId == playerBId)
              || (c.ParticipantAId == playerBId && c.ParticipantBId == playerAId), ct);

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
    public async Task<List<Message>> GetByConversationIdAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default)
        => await context.Messages
            .AsNoTracking()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.SentAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<int> CountByConversationIdAsync(Guid conversationId, CancellationToken ct = default)
        => await context.Messages.CountAsync(m => m.ConversationId == conversationId, ct);

    public async Task<List<Message>> GetByConversationIdIncludingDeletedAsync(Guid conversationId, int page, int pageSize, CancellationToken ct = default)
        => await context.Messages
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(m => m.ConversationId == conversationId)
            .OrderByDescending(m => m.SentAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<int> CountByConversationIdIncludingDeletedAsync(Guid conversationId, CancellationToken ct = default)
        => await context.Messages
            .IgnoreQueryFilters()
            .CountAsync(m => m.ConversationId == conversationId, ct);
}

public sealed class InviteRepository(ChatDbContext context) : IInviteRepository
{
    public async Task<Invite?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await context.Invites.FindAsync([id], ct);

    public async Task<Invite?> GetPendingByConversationAsync(Guid conversationId, CancellationToken ct = default)
        => await context.Invites.FirstOrDefaultAsync(
            i => i.ConversationId == conversationId && i.Status == InviteStatus.Pending, ct);

    public async Task<List<Invite>> GetExpiredPendingAsync(CancellationToken ct = default)
        => await context.Invites
            .Where(i => i.Status == InviteStatus.Pending && i.ExpiresAtUtc < DateTime.UtcNow)
            .ToListAsync(ct);

    public async Task<List<Invite>> GetByPlayerIdAsync(Guid playerId, CancellationToken ct = default)
        => await context.Invites
            .AsNoTracking()
            .Where(i => i.InviterId == playerId || i.InviteeId == playerId)
            .OrderByDescending(i => i.CreatedAtUtc)
            .ToListAsync(ct);

    public async Task AddAsync(Invite invite, CancellationToken ct = default)
        => await context.Invites.AddAsync(invite, ct);
}

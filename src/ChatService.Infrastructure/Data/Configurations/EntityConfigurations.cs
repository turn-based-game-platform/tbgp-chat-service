using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Infrastructure.Data.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    /// <summary>The unique index of a conversation's pair.</summary>
    public const string PairIndex = "ix_conversations_pair";

    /// <summary>The index of the second seat: the conversations a player sits second in.</summary>
    public const string SecondSeatIndex = "ix_conversations_participant_b_id";

    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ParticipantAId).IsRequired();
        builder.Property(x => x.ParticipantBId).IsRequired();

        // One conversation per pair: the pair is stored in one order (Conversation.OrderPair), so the lookup by pair is
        // one equality on this index, which also serves the lookup by the first seat. The second seat has its own.
        builder.HasIndex(x => new { x.ParticipantAId, x.ParticipantBId }, PairIndex).HasDatabaseName(PairIndex).IsUnique();
        builder.HasIndex(x => x.ParticipantBId, SecondSeatIndex).HasDatabaseName(SecondSeatIndex);
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.HasMany(x => x.Messages).WithOne().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    /// <summary>The index of a conversation's message feed, by id (also the foreign key's).</summary>
    public const string FeedIndex = "ix_messages_feed";

    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ConversationId).IsRequired();
        builder.Property(x => x.Body).IsRequired().HasMaxLength(Message.MaxBodyLength);
        builder.Property(x => x.SentAtUtc).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired();
        // The feed reads a conversation's messages by id (a UUIDv7 — the order they were sent), so one index serves it
        // both ways and from any cursor; players' reads and admin monitoring share it (deleted messages are few).
        builder.HasIndex(x => new { x.ConversationId, x.Id }, FeedIndex).HasDatabaseName(FeedIndex);
        // Soft-delete: hide deleted messages from all reads. Admin monitoring opts back in
        // via IgnoreQueryFilters. (Conversation is not soft-deletable, so the EF warning about
        // a filtered dependent on a required relationship is benign here.)
        builder.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class InviteConfiguration : IEntityTypeConfiguration<Invite>
{
    /// <summary>The partial unique index holding one pending invite per conversation.</summary>
    public const string OnePendingIndex = "ix_invites_one_pending";

    /// <summary>The partial index of the pending invites a player sent ("my invites").</summary>
    public const string PendingByInviterIndex = "ix_invites_pending_inviter";

    /// <summary>The partial index of the pending invites a player received ("my invites").</summary>
    public const string PendingByInviteeIndex = "ix_invites_pending_invitee";

    // A partial index's predicate is SQL: the column's name is the snake_case one, the status stored by its name.
    private const string Pending = $"status = '{nameof(InviteStatus.Pending)}'";

    public void Configure(EntityTypeBuilder<Invite> builder)
    {
        builder.ToTable("invites");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ConversationId).IsRequired();
        builder.Property(x => x.InviterId).IsRequired();
        builder.Property(x => x.InviteeId).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ProposedConfig).IsRequired().HasColumnType("jsonb").HasDefaultValue("{}");
        builder.Property(x => x.ExpiresAtUtc).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.RespondedAtUtc);
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        // One pending invite per conversation, held by the database on every path; it is also the lookup of the pending
        // one.
        builder.HasIndex(x => x.ConversationId, OnePendingIndex).HasDatabaseName(OnePendingIndex).IsUnique().HasFilter(Pending);
        // "My invites" lists only pending ones, so its indexes hold only those: a player's resolved invites pile up, the
        // pending ones live minutes.
        builder.HasIndex(x => x.InviterId, PendingByInviterIndex).HasDatabaseName(PendingByInviterIndex).HasFilter(Pending);
        builder.HasIndex(x => x.InviteeId, PendingByInviteeIndex).HasDatabaseName(PendingByInviteeIndex).HasFilter(Pending);
        builder.Ignore(x => x.History);

        // An invite belongs to a conversation of this database: the database refuses one of no conversation. A conversation
        // is never deleted, so nothing cascades.
        builder.HasOne<Conversation>().WithMany().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InviteStatusHistoryConfiguration : IEntityTypeConfiguration<InviteStatusHistory>
{
    public void Configure(EntityTypeBuilder<InviteStatusHistory> builder)
    {
        builder.ToTable("invite_status_history");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.InviteId).IsRequired();
        builder.Property(x => x.FromStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ToStatus).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.TransitionedAtUtc).IsRequired();
        builder.Property(x => x.TransitionedBy);
        builder.HasIndex(x => x.InviteId);

        // The journal is mapped apart from its invite (no navigation), yet held to it by the database: an entry of no
        // invite is refused. Journals are only appended to, so nothing cascades.
        builder.HasOne<Invite>().WithMany().HasForeignKey(x => x.InviteId).OnDelete(DeleteBehavior.Restrict);
    }
}

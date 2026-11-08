using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Infrastructure.Data.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    /// <summary>The unique index of a conversation's pair.</summary>
    public const string PairIndex = "ix_conversations_pair";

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
        builder.HasIndex(x => x.ParticipantBId);
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        builder.HasMany(x => x.Messages).WithOne().HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        builder.Property<uint>("xmin").IsRowVersion().IsConcurrencyToken();
    }
}

public sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable("messages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ConversationId).IsRequired().HasColumnName("conversation_id");
        builder.Property(x => x.SenderId).HasColumnName("sender_id");
        builder.Property(x => x.Body).IsRequired().HasMaxLength(2000);
        builder.Property(x => x.SentAtUtc).IsRequired();
        builder.Property(x => x.IsDeleted).IsRequired().HasColumnName("is_deleted");
        builder.Property(x => x.DeletedAtUtc).HasColumnName("deleted_at_utc");
        builder.HasIndex(x => x.ConversationId);
        builder.HasIndex(x => x.SentAtUtc);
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
        builder.Property(x => x.CreatedBy).HasMaxLength(100);
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.Property(x => x.UpdatedBy).HasMaxLength(100);
        // One pending invite per conversation, held by the database on every path; it is also the lookup of the pending
        // one. (The filter is SQL: the column's name is the snake_case one, the status stored by its name.)
        builder.HasIndex(x => x.ConversationId, OnePendingIndex).HasDatabaseName(OnePendingIndex).IsUnique()
            .HasFilter($"status = '{nameof(InviteStatus.Pending)}'");
        builder.Ignore(x => x.History);
        builder.Property<uint>("xmin").IsRowVersion().IsConcurrencyToken();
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
    }
}

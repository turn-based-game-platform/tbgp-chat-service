using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TurnBasedGame.ChatService.Domain.Entities;

namespace TurnBasedGame.ChatService.Infrastructure.Data.Configurations;

public sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.ParticipantAId).IsRequired();
        builder.Property(x => x.ParticipantBId).IsRequired();
        builder.HasIndex(x => x.ParticipantAId);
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
        builder.HasIndex(x => x.ConversationId);
        builder.HasIndex(x => x.Status);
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

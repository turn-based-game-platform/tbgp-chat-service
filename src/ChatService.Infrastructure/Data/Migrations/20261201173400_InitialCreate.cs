using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TurnBasedGame.ChatService.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "conversations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                participant_a_id = table.Column<Guid>(type: "uuid", nullable: false),
                participant_b_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_conversations", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "inbox_state",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                message_id = table.Column<Guid>(type: "uuid", nullable: false),
                consumer_id = table.Column<Guid>(type: "uuid", nullable: false),
                lock_id = table.Column<Guid>(type: "uuid", nullable: false),
                row_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true),
                received = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                receive_count = table.Column<int>(type: "integer", nullable: false),
                expiration_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                consumed = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                delivered = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_sequence_number = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_inbox_state", x => x.id);
                table.UniqueConstraint("ak_inbox_state_message_id_consumer_id", x => new { x.message_id, x.consumer_id });
            });

        migrationBuilder.CreateTable(
            name: "outbox_state",
            columns: table => new
            {
                outbox_id = table.Column<Guid>(type: "uuid", nullable: false),
                lock_id = table.Column<Guid>(type: "uuid", nullable: false),
                row_version = table.Column<byte[]>(type: "bytea", rowVersion: true, nullable: true),
                created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                delivered = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_sequence_number = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox_state", x => x.outbox_id);
            });

        migrationBuilder.CreateTable(
            name: "invites",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                inviter_id = table.Column<Guid>(type: "uuid", nullable: false),
                invitee_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                proposed_config = table.Column<string>(type: "jsonb", nullable: false, defaultValue: "{}"),
                expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                responded_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_invites", x => x.id);
                table.ForeignKey(
                    name: "fk_invites_conversations_conversation_id",
                    column: x => x.conversation_id,
                    principalTable: "conversations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "messages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                sender_id = table.Column<Guid>(type: "uuid", nullable: true),
                body = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                sent_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                deleted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_messages", x => x.id);
                table.ForeignKey(
                    name: "fk_messages_conversations_conversation_id",
                    column: x => x.conversation_id,
                    principalTable: "conversations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "outbox_message",
            columns: table => new
            {
                sequence_number = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                enqueue_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                sent_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                headers = table.Column<string>(type: "text", nullable: true),
                properties = table.Column<string>(type: "text", nullable: true),
                inbox_message_id = table.Column<Guid>(type: "uuid", nullable: true),
                inbox_consumer_id = table.Column<Guid>(type: "uuid", nullable: true),
                outbox_id = table.Column<Guid>(type: "uuid", nullable: true),
                message_id = table.Column<Guid>(type: "uuid", nullable: false),
                content_type = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                message_type = table.Column<string>(type: "text", nullable: false),
                body = table.Column<string>(type: "text", nullable: false),
                conversation_id = table.Column<Guid>(type: "uuid", nullable: true),
                correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                initiator_id = table.Column<Guid>(type: "uuid", nullable: true),
                request_id = table.Column<Guid>(type: "uuid", nullable: true),
                source_address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                destination_address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                response_address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                fault_address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                expiration_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox_message", x => x.sequence_number);
                table.ForeignKey(
                    name: "fk_outbox_message_inbox_state_inbox_message_id_inbox_consumer_",
                    columns: x => new { x.inbox_message_id, x.inbox_consumer_id },
                    principalTable: "inbox_state",
                    principalColumns: new[] { "message_id", "consumer_id" });
                table.ForeignKey(
                    name: "fk_outbox_message_outbox_state_outbox_id",
                    column: x => x.outbox_id,
                    principalTable: "outbox_state",
                    principalColumn: "outbox_id");
            });

        migrationBuilder.CreateTable(
            name: "invite_status_history",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                invite_id = table.Column<Guid>(type: "uuid", nullable: false),
                from_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                to_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                transitioned_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                transitioned_by = table.Column<Guid>(type: "uuid", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_invite_status_history", x => x.id);
                table.ForeignKey(
                    name: "fk_invite_status_history_invites_invite_id",
                    column: x => x.invite_id,
                    principalTable: "invites",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_conversations_pair",
            table: "conversations",
            columns: new[] { "participant_a_id", "participant_b_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_conversations_participant_b_id",
            table: "conversations",
            column: "participant_b_id");

        migrationBuilder.CreateIndex(
            name: "ix_inbox_state_delivered",
            table: "inbox_state",
            column: "delivered");

        migrationBuilder.CreateIndex(
            name: "ix_invite_status_history_invite_id",
            table: "invite_status_history",
            column: "invite_id");

        migrationBuilder.CreateIndex(
            name: "ix_invites_one_pending",
            table: "invites",
            column: "conversation_id",
            unique: true,
            filter: "status = 'Pending'");

        migrationBuilder.CreateIndex(
            name: "ix_invites_pending_invitee",
            table: "invites",
            column: "invitee_id",
            filter: "status = 'Pending'");

        migrationBuilder.CreateIndex(
            name: "ix_invites_pending_inviter",
            table: "invites",
            column: "inviter_id",
            filter: "status = 'Pending'");

        migrationBuilder.CreateIndex(
            name: "ix_messages_feed",
            table: "messages",
            columns: new[] { "conversation_id", "id" });

        migrationBuilder.CreateIndex(
            name: "ix_outbox_message_enqueue_time",
            table: "outbox_message",
            column: "enqueue_time");

        migrationBuilder.CreateIndex(
            name: "ix_outbox_message_expiration_time",
            table: "outbox_message",
            column: "expiration_time");

        migrationBuilder.CreateIndex(
            name: "ix_outbox_message_inbox_message_id_inbox_consumer_id_sequence_",
            table: "outbox_message",
            columns: new[] { "inbox_message_id", "inbox_consumer_id", "sequence_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_message_outbox_id_sequence_number",
            table: "outbox_message",
            columns: new[] { "outbox_id", "sequence_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_state_created",
            table: "outbox_state",
            column: "created");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "invite_status_history");

        migrationBuilder.DropTable(
            name: "messages");

        migrationBuilder.DropTable(
            name: "outbox_message");

        migrationBuilder.DropTable(
            name: "invites");

        migrationBuilder.DropTable(
            name: "inbox_state");

        migrationBuilder.DropTable(
            name: "outbox_state");

        migrationBuilder.DropTable(
            name: "conversations");
    }
}

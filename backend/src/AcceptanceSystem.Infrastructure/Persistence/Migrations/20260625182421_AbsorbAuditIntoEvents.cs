using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AbsorbAuditIntoEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_audit_log_entries_audit_log_entry_id",
                table: "attachments");

            migrationBuilder.DropForeignKey(
                name: "fk_attachments_resolutions_resolution_id",
                table: "attachments");

            migrationBuilder.DropTable(
                name: "audit_log");

            migrationBuilder.DropTable(
                name: "resolutions");

            migrationBuilder.DropIndex(
                name: "ix_attachments_audit_log_entry_id",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "audit_log_entry_id",
                table: "attachments");

            migrationBuilder.DropSequence(
                name: "resolutions_sequence_seq");

            migrationBuilder.RenameColumn(
                name: "resolution_id",
                table: "attachments",
                newName: "event_id");

            migrationBuilder.RenameIndex(
                name: "ix_attachments_resolution_id",
                table: "attachments",
                newName: "ix_attachments_event_id");

            migrationBuilder.CreateSequence(
                name: "acceptance_events_sequence_seq");

            migrationBuilder.CreateTable(
                name: "acceptance_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    sub_task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    stage_id = table.Column<Guid>(type: "uuid", nullable: true),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: true),
                    outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    sequence = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('acceptance_events_sequence_seq')"),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_acceptance_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_acceptance_events_acceptance_tasks_task_id",
                        column: x => x.task_id,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_acceptance_events_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_acceptance_events_stages_stage_id",
                        column: x => x.stage_id,
                        principalTable: "stages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_acceptance_events_sub_tasks_sub_task_id",
                        column: x => x.sub_task_id,
                        principalTable: "sub_tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_acceptance_events_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_acceptance_events_actor_id",
                table: "acceptance_events",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "ix_acceptance_events_contract_id",
                table: "acceptance_events",
                column: "contract_id");

            migrationBuilder.CreateIndex(
                name: "ix_acceptance_events_sequence",
                table: "acceptance_events",
                column: "sequence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_acceptance_events_stage_id",
                table: "acceptance_events",
                column: "stage_id");

            migrationBuilder.CreateIndex(
                name: "ix_acceptance_events_sub_task_id",
                table: "acceptance_events",
                column: "sub_task_id");

            migrationBuilder.CreateIndex(
                name: "ix_acceptance_events_task_id",
                table: "acceptance_events",
                column: "task_id");

            // Унаследованные привязки указывали на удалённые resolutions; acceptance_events создана
            // пустой, поэтому перед FK обнуляем осиротевшие event_id (на greenfield — no-op).
            migrationBuilder.Sql("UPDATE attachments SET event_id = NULL WHERE event_id IS NOT NULL;");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_acceptance_events_event_id",
                table: "attachments",
                column: "event_id",
                principalTable: "acceptance_events",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_acceptance_events_event_id",
                table: "attachments");

            migrationBuilder.DropTable(
                name: "acceptance_events");

            migrationBuilder.DropSequence(
                name: "acceptance_events_sequence_seq");

            migrationBuilder.RenameColumn(
                name: "event_id",
                table: "attachments",
                newName: "resolution_id");

            migrationBuilder.RenameIndex(
                name: "ix_attachments_event_id",
                table: "attachments",
                newName: "ix_attachments_resolution_id");

            migrationBuilder.CreateSequence(
                name: "resolutions_sequence_seq");

            migrationBuilder.AddColumn<Guid>(
                name: "audit_log_entry_id",
                table: "attachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "audit_log",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    actor_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    details = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    new_status = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    old_status = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_log", x => x.id);
                    table.ForeignKey(
                        name: "fk_audit_log_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resolutions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    kind = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    outcome = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false, defaultValueSql: "nextval('resolutions_sequence_seq')"),
                    severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    sub_task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    target_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    task_id = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_resolutions", x => x.id);
                    table.ForeignKey(
                        name: "fk_resolutions_sub_tasks_sub_task_id",
                        column: x => x.sub_task_id,
                        principalTable: "sub_tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_resolutions_tasks_task_id",
                        column: x => x.task_id,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_resolutions_users_actor_id",
                        column: x => x.actor_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_attachments_audit_log_entry_id",
                table: "attachments",
                column: "audit_log_entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_actor_id",
                table: "audit_log",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_entity_type_entity_id",
                table: "audit_log",
                columns: new[] { "entity_type", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "ix_resolutions_actor_id",
                table: "resolutions",
                column: "actor_id");

            migrationBuilder.CreateIndex(
                name: "ix_resolutions_sequence",
                table: "resolutions",
                column: "sequence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_resolutions_sub_task_id",
                table: "resolutions",
                column: "sub_task_id");

            migrationBuilder.CreateIndex(
                name: "ix_resolutions_task_id",
                table: "resolutions",
                column: "task_id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_audit_log_entries_audit_log_entry_id",
                table: "attachments",
                column: "audit_log_entry_id",
                principalTable: "audit_log",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_resolutions_resolution_id",
                table: "attachments",
                column: "resolution_id",
                principalTable: "resolutions",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}

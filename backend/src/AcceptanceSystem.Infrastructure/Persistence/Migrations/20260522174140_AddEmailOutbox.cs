using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_contract_users_owner_id",
                table: "contract");

            migrationBuilder.DropForeignKey(
                name: "fk_contract_file_contract_contract_id",
                table: "contract_file");

            migrationBuilder.DropForeignKey(
                name: "fk_contract_file_users_uploaded_by_id",
                table: "contract_file");

            migrationBuilder.DropForeignKey(
                name: "fk_notification_users_user_id",
                table: "notification");

            migrationBuilder.DropForeignKey(
                name: "fk_stage_contract_contract_id",
                table: "stage");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_task_acceptance_task_task_id",
                table: "sub_task");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_task_users_assignee_id",
                table: "sub_task");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_task_users_decided_by_id",
                table: "sub_task");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_task_template_users_created_by_id",
                table: "sub_task_template");

            migrationBuilder.DropForeignKey(
                name: "fk_tasks_stage_stage_id",
                table: "tasks");

            migrationBuilder.DropPrimaryKey(
                name: "pk_sub_task_template",
                table: "sub_task_template");

            migrationBuilder.DropPrimaryKey(
                name: "pk_sub_task",
                table: "sub_task");

            migrationBuilder.DropPrimaryKey(
                name: "pk_stage",
                table: "stage");

            migrationBuilder.DropPrimaryKey(
                name: "pk_notification",
                table: "notification");

            migrationBuilder.DropPrimaryKey(
                name: "pk_contract_file",
                table: "contract_file");

            migrationBuilder.DropPrimaryKey(
                name: "pk_contract",
                table: "contract");

            migrationBuilder.RenameTable(
                name: "sub_task_template",
                newName: "sub_task_templates");

            migrationBuilder.RenameTable(
                name: "sub_task",
                newName: "sub_tasks");

            migrationBuilder.RenameTable(
                name: "stage",
                newName: "stages");

            migrationBuilder.RenameTable(
                name: "notification",
                newName: "notifications");

            migrationBuilder.RenameTable(
                name: "contract_file",
                newName: "contract_files");

            migrationBuilder.RenameTable(
                name: "contract",
                newName: "contracts");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_template_role",
                table: "sub_task_templates",
                newName: "ix_sub_task_templates_role");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_template_created_by_id",
                table: "sub_task_templates",
                newName: "ix_sub_task_templates_created_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_task_id",
                table: "sub_tasks",
                newName: "ix_sub_tasks_task_id");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_decided_by_id",
                table: "sub_tasks",
                newName: "ix_sub_tasks_decided_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_assignee_id",
                table: "sub_tasks",
                newName: "ix_sub_tasks_assignee_id");

            migrationBuilder.RenameIndex(
                name: "ix_stage_contract_id_order_number",
                table: "stages",
                newName: "ix_stages_contract_id_order_number");

            migrationBuilder.RenameIndex(
                name: "ix_notification_user_id_created_at",
                table: "notifications",
                newName: "ix_notifications_user_id_created_at");

            migrationBuilder.RenameIndex(
                name: "ix_contract_file_uploaded_by_id",
                table: "contract_files",
                newName: "ix_contract_files_uploaded_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_contract_file_contract_id_kind_version",
                table: "contract_files",
                newName: "ix_contract_files_contract_id_kind_version");

            migrationBuilder.RenameIndex(
                name: "ix_contract_file_contract_id",
                table: "contract_files",
                newName: "ix_contract_files_contract_id");

            migrationBuilder.RenameIndex(
                name: "ix_contract_owner_id",
                table: "contracts",
                newName: "ix_contracts_owner_id");

            migrationBuilder.RenameIndex(
                name: "ix_contract_number",
                table: "contracts",
                newName: "ix_contracts_number");

            migrationBuilder.AddPrimaryKey(
                name: "pk_sub_task_templates",
                table: "sub_task_templates",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_sub_tasks",
                table: "sub_tasks",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_stages",
                table: "stages",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_notifications",
                table: "notifications",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_contract_files",
                table: "contract_files",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_contracts",
                table: "contracts",
                column: "id");

            migrationBuilder.CreateTable(
                name: "email_outbox_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    notification_id = table.Column<Guid>(type: "uuid", nullable: false),
                    to = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    subject = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    sent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    retry_count = table.Column<int>(type: "integer", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_email_outbox_entries", x => x.id);
                    table.ForeignKey(
                        name: "fk_email_outbox_entries_notifications_notification_id",
                        column: x => x.notification_id,
                        principalTable: "notifications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_email_outbox_entries_notification_id",
                table: "email_outbox_entries",
                column: "notification_id");

            migrationBuilder.CreateIndex(
                name: "ix_email_outbox_entries_sent_at_retry_count_created_at",
                table: "email_outbox_entries",
                columns: new[] { "sent_at", "retry_count", "created_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_contract_files_contracts_contract_id",
                table: "contract_files",
                column: "contract_id",
                principalTable: "contracts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contract_files_users_uploaded_by_id",
                table: "contract_files",
                column: "uploaded_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contracts_users_owner_id",
                table: "contracts",
                column: "owner_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_notifications_users_user_id",
                table: "notifications",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_stages_contracts_contract_id",
                table: "stages",
                column: "contract_id",
                principalTable: "contracts",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_task_templates_users_created_by_id",
                table: "sub_task_templates",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_tasks_acceptance_tasks_task_id",
                table: "sub_tasks",
                column: "task_id",
                principalTable: "tasks",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_tasks_users_assignee_id",
                table: "sub_tasks",
                column: "assignee_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_tasks_users_decided_by_id",
                table: "sub_tasks",
                column: "decided_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_tasks_stages_stage_id",
                table: "tasks",
                column: "stage_id",
                principalTable: "stages",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_contract_files_contracts_contract_id",
                table: "contract_files");

            migrationBuilder.DropForeignKey(
                name: "fk_contract_files_users_uploaded_by_id",
                table: "contract_files");

            migrationBuilder.DropForeignKey(
                name: "fk_contracts_users_owner_id",
                table: "contracts");

            migrationBuilder.DropForeignKey(
                name: "fk_notifications_users_user_id",
                table: "notifications");

            migrationBuilder.DropForeignKey(
                name: "fk_stages_contracts_contract_id",
                table: "stages");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_task_templates_users_created_by_id",
                table: "sub_task_templates");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_tasks_acceptance_tasks_task_id",
                table: "sub_tasks");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_tasks_users_assignee_id",
                table: "sub_tasks");

            migrationBuilder.DropForeignKey(
                name: "fk_sub_tasks_users_decided_by_id",
                table: "sub_tasks");

            migrationBuilder.DropForeignKey(
                name: "fk_tasks_stages_stage_id",
                table: "tasks");

            migrationBuilder.DropTable(
                name: "email_outbox_entries");

            migrationBuilder.DropPrimaryKey(
                name: "pk_sub_tasks",
                table: "sub_tasks");

            migrationBuilder.DropPrimaryKey(
                name: "pk_sub_task_templates",
                table: "sub_task_templates");

            migrationBuilder.DropPrimaryKey(
                name: "pk_stages",
                table: "stages");

            migrationBuilder.DropPrimaryKey(
                name: "pk_notifications",
                table: "notifications");

            migrationBuilder.DropPrimaryKey(
                name: "pk_contracts",
                table: "contracts");

            migrationBuilder.DropPrimaryKey(
                name: "pk_contract_files",
                table: "contract_files");

            migrationBuilder.RenameTable(
                name: "sub_tasks",
                newName: "sub_task");

            migrationBuilder.RenameTable(
                name: "sub_task_templates",
                newName: "sub_task_template");

            migrationBuilder.RenameTable(
                name: "stages",
                newName: "stage");

            migrationBuilder.RenameTable(
                name: "notifications",
                newName: "notification");

            migrationBuilder.RenameTable(
                name: "contracts",
                newName: "contract");

            migrationBuilder.RenameTable(
                name: "contract_files",
                newName: "contract_file");

            migrationBuilder.RenameIndex(
                name: "ix_sub_tasks_task_id",
                table: "sub_task",
                newName: "ix_sub_task_task_id");

            migrationBuilder.RenameIndex(
                name: "ix_sub_tasks_decided_by_id",
                table: "sub_task",
                newName: "ix_sub_task_decided_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_sub_tasks_assignee_id",
                table: "sub_task",
                newName: "ix_sub_task_assignee_id");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_templates_role",
                table: "sub_task_template",
                newName: "ix_sub_task_template_role");

            migrationBuilder.RenameIndex(
                name: "ix_sub_task_templates_created_by_id",
                table: "sub_task_template",
                newName: "ix_sub_task_template_created_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_stages_contract_id_order_number",
                table: "stage",
                newName: "ix_stage_contract_id_order_number");

            migrationBuilder.RenameIndex(
                name: "ix_notifications_user_id_created_at",
                table: "notification",
                newName: "ix_notification_user_id_created_at");

            migrationBuilder.RenameIndex(
                name: "ix_contracts_owner_id",
                table: "contract",
                newName: "ix_contract_owner_id");

            migrationBuilder.RenameIndex(
                name: "ix_contracts_number",
                table: "contract",
                newName: "ix_contract_number");

            migrationBuilder.RenameIndex(
                name: "ix_contract_files_uploaded_by_id",
                table: "contract_file",
                newName: "ix_contract_file_uploaded_by_id");

            migrationBuilder.RenameIndex(
                name: "ix_contract_files_contract_id_kind_version",
                table: "contract_file",
                newName: "ix_contract_file_contract_id_kind_version");

            migrationBuilder.RenameIndex(
                name: "ix_contract_files_contract_id",
                table: "contract_file",
                newName: "ix_contract_file_contract_id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_sub_task",
                table: "sub_task",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_sub_task_template",
                table: "sub_task_template",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_stage",
                table: "stage",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_notification",
                table: "notification",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_contract",
                table: "contract",
                column: "id");

            migrationBuilder.AddPrimaryKey(
                name: "pk_contract_file",
                table: "contract_file",
                column: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_contract_users_owner_id",
                table: "contract",
                column: "owner_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contract_file_contract_contract_id",
                table: "contract_file",
                column: "contract_id",
                principalTable: "contract",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_contract_file_users_uploaded_by_id",
                table: "contract_file",
                column: "uploaded_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_notification_users_user_id",
                table: "notification",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_stage_contract_contract_id",
                table: "stage",
                column: "contract_id",
                principalTable: "contract",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_task_acceptance_task_task_id",
                table: "sub_task",
                column: "task_id",
                principalTable: "tasks",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_task_users_assignee_id",
                table: "sub_task",
                column: "assignee_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_task_users_decided_by_id",
                table: "sub_task",
                column: "decided_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_sub_task_template_users_created_by_id",
                table: "sub_task_template",
                column: "created_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_tasks_stage_stage_id",
                table: "tasks",
                column: "stage_id",
                principalTable: "stage",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

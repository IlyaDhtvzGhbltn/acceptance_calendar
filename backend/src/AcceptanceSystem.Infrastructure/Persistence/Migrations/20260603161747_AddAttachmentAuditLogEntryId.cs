using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttachmentAuditLogEntryId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "audit_log_entry_id",
                table: "attachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_attachments_audit_log_entry_id",
                table: "attachments",
                column: "audit_log_entry_id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_audit_log_entries_audit_log_entry_id",
                table: "attachments",
                column: "audit_log_entry_id",
                principalTable: "audit_log",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_audit_log_entries_audit_log_entry_id",
                table: "attachments");

            migrationBuilder.DropIndex(
                name: "ix_attachments_audit_log_entry_id",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "audit_log_entry_id",
                table: "attachments");
        }
    }
}

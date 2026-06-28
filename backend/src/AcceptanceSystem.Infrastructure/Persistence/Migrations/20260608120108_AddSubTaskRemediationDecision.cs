using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubTaskRemediationDecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "remediation_decided_at",
                table: "sub_tasks",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "remediation_decided_by_id",
                table: "sub_tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_sub_tasks_remediation_decided_by_id",
                table: "sub_tasks",
                column: "remediation_decided_by_id");

            migrationBuilder.AddForeignKey(
                name: "fk_sub_tasks_users_remediation_decided_by_id",
                table: "sub_tasks",
                column: "remediation_decided_by_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_sub_tasks_users_remediation_decided_by_id",
                table: "sub_tasks");

            migrationBuilder.DropIndex(
                name: "ix_sub_tasks_remediation_decided_by_id",
                table: "sub_tasks");

            migrationBuilder.DropColumn(
                name: "remediation_decided_at",
                table: "sub_tasks");

            migrationBuilder.DropColumn(
                name: "remediation_decided_by_id",
                table: "sub_tasks");
        }
    }
}

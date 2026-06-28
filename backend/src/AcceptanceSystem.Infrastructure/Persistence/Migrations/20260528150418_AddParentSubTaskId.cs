using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddParentSubTaskId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "parent_sub_task_id",
                table: "sub_tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_sub_tasks_parent_sub_task_id",
                table: "sub_tasks",
                column: "parent_sub_task_id");

            migrationBuilder.AddForeignKey(
                name: "fk_sub_tasks_sub_tasks_parent_sub_task_id",
                table: "sub_tasks",
                column: "parent_sub_task_id",
                principalTable: "sub_tasks",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_sub_tasks_sub_tasks_parent_sub_task_id",
                table: "sub_tasks");

            migrationBuilder.DropIndex(
                name: "ix_sub_tasks_parent_sub_task_id",
                table: "sub_tasks");

            migrationBuilder.DropColumn(
                name: "parent_sub_task_id",
                table: "sub_tasks");
        }
    }
}

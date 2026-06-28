using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixParentTaskUniqueIndexSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tasks_parent_task_id",
                table: "tasks");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_parent_task_id",
                table: "tasks",
                column: "parent_task_id",
                unique: true,
                filter: "parent_task_id IS NOT NULL AND deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tasks_parent_task_id",
                table: "tasks");

            migrationBuilder.CreateIndex(
                name: "ix_tasks_parent_task_id",
                table: "tasks",
                column: "parent_task_id",
                unique: true,
                filter: "parent_task_id IS NOT NULL");
        }
    }
}

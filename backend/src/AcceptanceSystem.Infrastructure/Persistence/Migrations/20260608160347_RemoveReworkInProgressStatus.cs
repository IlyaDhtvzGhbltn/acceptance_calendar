using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveReworkInProgressStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Статус ReworkInProgress удалён: круг доработки подаётся сразу в PendingValidation.
            // Схема не меняется (status хранится строкой); переносим возможные старые записи.
            migrationBuilder.Sql(
                "UPDATE tasks SET status = 'PendingValidation' WHERE status = 'ReworkInProgress';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Необратимо: фаза ReworkInProgress больше не существует в модели.
        }
    }
}

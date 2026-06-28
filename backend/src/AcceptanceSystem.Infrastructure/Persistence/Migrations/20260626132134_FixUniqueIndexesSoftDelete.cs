using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixUniqueIndexesSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_stages_contract_id_order_number",
                table: "stages");

            migrationBuilder.DropIndex(
                name: "ix_contracts_number",
                table: "contracts");

            migrationBuilder.CreateIndex(
                name: "ix_stages_contract_id_order_number",
                table: "stages",
                columns: new[] { "contract_id", "order_number" },
                unique: true,
                filter: "deleted_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_contracts_number",
                table: "contracts",
                column: "number",
                unique: true,
                filter: "deleted_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Возврат к нефильтрованной уникальности упадёт, если после Up в БД появились пары
            // «живая + soft-deleted строка» с одинаковым ключом (что Up как раз и разрешает) —
            // перед откатом такие пары нужно вычистить.
            migrationBuilder.DropIndex(
                name: "ix_stages_contract_id_order_number",
                table: "stages");

            migrationBuilder.DropIndex(
                name: "ix_contracts_number",
                table: "contracts");

            migrationBuilder.CreateIndex(
                name: "ix_stages_contract_id_order_number",
                table: "stages",
                columns: new[] { "contract_id", "order_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_contracts_number",
                table: "contracts",
                column: "number",
                unique: true);
        }
    }
}

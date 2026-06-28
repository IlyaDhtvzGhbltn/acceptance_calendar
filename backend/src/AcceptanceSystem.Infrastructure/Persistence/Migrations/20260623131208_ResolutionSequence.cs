using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResolutionSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_resolutions_sequence",
                table: "resolutions");

            migrationBuilder.CreateSequence(
                name: "resolutions_sequence_seq");

            // Выравниваем последовательность на max уже существующих Sequence (+1): на чистой БД
            // даёт старт с 1, на БД с резолюциями от прежнего ручного max+1 — исключает коллизию
            // первого nextval с уникальным индексом.
            migrationBuilder.Sql(
                "SELECT setval('resolutions_sequence_seq', COALESCE((SELECT MAX(sequence) FROM resolutions), 0) + 1, false);");

            migrationBuilder.AlterColumn<long>(
                name: "sequence",
                table: "resolutions",
                type: "bigint",
                nullable: false,
                defaultValueSql: "nextval('resolutions_sequence_seq')",
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.CreateIndex(
                name: "ix_resolutions_sequence",
                table: "resolutions",
                column: "sequence",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_resolutions_sequence",
                table: "resolutions");

            migrationBuilder.DropSequence(
                name: "resolutions_sequence_seq");

            migrationBuilder.AlterColumn<long>(
                name: "sequence",
                table: "resolutions",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldDefaultValueSql: "nextval('resolutions_sequence_seq')");

            migrationBuilder.CreateIndex(
                name: "ix_resolutions_sequence",
                table: "resolutions",
                column: "sequence");
        }
    }
}

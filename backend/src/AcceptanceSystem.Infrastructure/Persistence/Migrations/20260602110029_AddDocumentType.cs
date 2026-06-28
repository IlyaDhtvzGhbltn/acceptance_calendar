using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "document_types",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    order_number = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    used_in_modernization = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    used_in_maintenance = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    used_in_maintenance_adaptive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    required_for_analyst = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    required_for_sre = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    required_for_release_manager = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_types", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_document_types_order_number",
                table: "document_types",
                column: "order_number");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "document_types");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AcceptanceSystem.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttachmentDocumentType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "document_type_id",
                table: "attachments",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_attachments_document_type_id",
                table: "attachments",
                column: "document_type_id");

            migrationBuilder.AddForeignKey(
                name: "fk_attachments_document_types_document_type_id",
                table: "attachments",
                column: "document_type_id",
                principalTable: "document_types",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_attachments_document_types_document_type_id",
                table: "attachments");

            migrationBuilder.DropIndex(
                name: "ix_attachments_document_type_id",
                table: "attachments");

            migrationBuilder.DropColumn(
                name: "document_type_id",
                table: "attachments");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FiscalDocuments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipient : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RecipientCpfCnpj",
                table: "documents",
                type: "character varying(14)",
                maxLength: 14,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_documents_RecipientCpfCnpj_IssuedAt",
                table: "documents",
                columns: new[] { "RecipientCpfCnpj", "IssuedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_documents_RecipientCpfCnpj_IssuedAt",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "RecipientCpfCnpj",
                table: "documents");
        }
    }
}

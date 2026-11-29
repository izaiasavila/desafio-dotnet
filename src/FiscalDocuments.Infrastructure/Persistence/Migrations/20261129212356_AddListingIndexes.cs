using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FiscalDocuments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddListingIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_documents_IssuedAt_Id",
                table: "documents",
                columns: new[] { "IssuedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_documents_IssuerCpfCnpj_IssuedAt",
                table: "documents",
                columns: new[] { "IssuerCpfCnpj", "IssuedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_documents_IssuedAt_Id",
                table: "documents");

            migrationBuilder.DropIndex(
                name: "IX_documents_IssuerCpfCnpj_IssuedAt",
                table: "documents");
        }
    }
}

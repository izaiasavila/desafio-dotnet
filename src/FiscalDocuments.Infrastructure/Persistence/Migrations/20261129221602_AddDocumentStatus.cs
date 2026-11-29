using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FiscalDocuments.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "documents",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                // Os documentos gravados antes do status entram como recebidos
                defaultValue: "Received");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "documents");
        }
    }
}

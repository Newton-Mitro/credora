using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CustomerDocumentTitle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "customer_documents",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");
            migrationBuilder.Sql(
                "UPDATE \"customer_documents\" SET \"Title\" = CASE WHEN COALESCE(\"FileName\", '') = '' THEN 'Customer document' ELSE left(\"FileName\", 150) END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Title",
                table: "customer_documents");
        }
    }
}

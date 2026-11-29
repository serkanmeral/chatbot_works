using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace CarbonIT.Helpdesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TextOnlyEmbeddings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Vector>(
                name: "embedding",
                table: "knowledge_chunks",
                type: "vector",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Vector>(
                name: "embedding",
                table: "knowledge_chunks",
                type: "vector",
                nullable: false,
                oldClrType: typeof(Vector),
                oldType: "vector",
                oldNullable: true);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarbonIT.Helpdesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuestionAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "answer",
                table: "questions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sources",
                table: "questions",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "answer",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "sources",
                table: "questions");
        }
    }
}

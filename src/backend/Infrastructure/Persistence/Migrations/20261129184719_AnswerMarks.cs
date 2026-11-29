using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarbonIT.Helpdesk.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AnswerMarks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "mark",
                table: "questions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "reason",
                table: "questions",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "mark",
                table: "questions");

            migrationBuilder.DropColumn(
                name: "reason",
                table: "questions");
        }
    }
}

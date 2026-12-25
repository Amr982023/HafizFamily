using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dafter.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MemoryDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Day",
                table: "memories",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Month",
                table: "memories",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Day",
                table: "memories");

            migrationBuilder.DropColumn(
                name: "Month",
                table: "memories");
        }
    }
}

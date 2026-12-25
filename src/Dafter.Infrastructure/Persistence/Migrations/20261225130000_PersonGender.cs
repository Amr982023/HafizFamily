using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dafter.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonGender : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Gender",
                table: "people",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Gender",
                table: "people");
        }
    }
}

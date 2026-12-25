using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dafter.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonPhoto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PhotoImageId",
                table: "people",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoImageId",
                table: "people");
        }
    }
}

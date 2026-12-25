using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dafter.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EngagementTargets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_comments_PostId",
                table: "comments");

            migrationBuilder.RenameColumn(
                name: "PostId",
                table: "comments",
                newName: "TargetId");

            migrationBuilder.AddColumn<string>(
                name: "Target",
                table: "comments",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            // Every comment that exists today hangs off a post; say so before the index goes in.
            migrationBuilder.Sql("UPDATE comments SET \"Target\" = 'Post';");

            migrationBuilder.CreateIndex(
                name: "IX_comments_Target_TargetId",
                table: "comments",
                columns: new[] { "Target", "TargetId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_comments_Target_TargetId",
                table: "comments");

            migrationBuilder.DropColumn(
                name: "Target",
                table: "comments");

            migrationBuilder.RenameColumn(
                name: "TargetId",
                table: "comments",
                newName: "PostId");

            migrationBuilder.CreateIndex(
                name: "IX_comments_PostId",
                table: "comments",
                column: "PostId");
        }
    }
}

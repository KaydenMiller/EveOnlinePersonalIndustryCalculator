using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class UpdateUserModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "token_expired_at",
                table: "user",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "token_issued_at",
                table: "user",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_characters_character_id",
                table: "characters",
                column: "character_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_characters_character_id",
                table: "characters");

            migrationBuilder.DropColumn(
                name: "token_expired_at",
                table: "user");

            migrationBuilder.DropColumn(
                name: "token_issued_at",
                table: "user");
        }
    }
}

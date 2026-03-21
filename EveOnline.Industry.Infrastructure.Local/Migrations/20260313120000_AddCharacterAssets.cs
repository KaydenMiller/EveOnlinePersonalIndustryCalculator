using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "character_assets",
                columns: table => new
                {
                    item_id = table.Column<long>(type: "INTEGER", nullable: false),
                    character_id = table.Column<long>(type: "INTEGER", nullable: false),
                    type_id = table.Column<int>(type: "INTEGER", nullable: false),
                    location_id = table.Column<long>(type: "INTEGER", nullable: false),
                    location_flag = table.Column<string>(type: "TEXT", nullable: false, defaultValue: ""),
                    location_type = table.Column<string>(type: "TEXT", nullable: false, defaultValue: ""),
                    quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    is_singleton = table.Column<bool>(type: "INTEGER", nullable: false),
                    type_name = table.Column<string>(type: "TEXT", nullable: false, defaultValue: ""),
                    location_name = table.Column<string>(type: "TEXT", nullable: true),
                    volume = table.Column<double>(type: "REAL", nullable: true),
                    synced_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_character_assets", x => x.item_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_character_assets_character_id",
                table: "character_assets",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "IX_character_assets_character_id_location_id",
                table: "character_assets",
                columns: new[] { "character_id", "location_id" });

            migrationBuilder.CreateIndex(
                name: "IX_character_assets_character_id_type_id",
                table: "character_assets",
                columns: new[] { "character_id", "type_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "character_assets");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterSkills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "character_skill_summaries",
                columns: table => new
                {
                    character_id = table.Column<long>(type: "INTEGER", nullable: false),
                    total_sp = table.Column<long>(type: "INTEGER", nullable: false),
                    unallocated_sp = table.Column<long>(type: "INTEGER", nullable: false),
                    synced_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_character_skill_summaries", x => x.character_id);
                });

            migrationBuilder.CreateTable(
                name: "character_skills",
                columns: table => new
                {
                    character_id = table.Column<long>(type: "INTEGER", nullable: false),
                    skill_id = table.Column<int>(type: "INTEGER", nullable: false),
                    skill_name = table.Column<string>(type: "TEXT", nullable: false),
                    group_name = table.Column<string>(type: "TEXT", nullable: false),
                    group_id = table.Column<int>(type: "INTEGER", nullable: false),
                    active_skill_level = table.Column<int>(type: "INTEGER", nullable: false),
                    trained_skill_level = table.Column<int>(type: "INTEGER", nullable: false),
                    skillpoints_in_skill = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_character_skills", x => new { x.character_id, x.skill_id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_character_skills_character_id",
                table: "character_skills",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "IX_character_skills_character_id_group_id",
                table: "character_skills",
                columns: new[] { "character_id", "group_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "character_skill_summaries");

            migrationBuilder.DropTable(
                name: "character_skills");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddIndustryJobsAndBlueprints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "character_blueprints",
                columns: table => new
                {
                    item_id = table.Column<long>(type: "INTEGER", nullable: false),
                    character_id = table.Column<long>(type: "INTEGER", nullable: false),
                    type_id = table.Column<int>(type: "INTEGER", nullable: false),
                    type_name = table.Column<string>(type: "TEXT", nullable: false),
                    location_id = table.Column<long>(type: "INTEGER", nullable: false),
                    location_flag = table.Column<string>(type: "TEXT", nullable: false),
                    material_efficiency = table.Column<int>(type: "INTEGER", nullable: false),
                    time_efficiency = table.Column<int>(type: "INTEGER", nullable: false),
                    blueprint_type = table.Column<int>(type: "INTEGER", nullable: false),
                    runs = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_character_blueprints", x => x.item_id);
                });

            migrationBuilder.CreateTable(
                name: "industry_jobs",
                columns: table => new
                {
                    job_id = table.Column<int>(type: "INTEGER", nullable: false),
                    installer_id = table.Column<long>(type: "INTEGER", nullable: false),
                    facility_id = table.Column<long>(type: "INTEGER", nullable: false),
                    station_id = table.Column<long>(type: "INTEGER", nullable: false),
                    activity_id = table.Column<int>(type: "INTEGER", nullable: false),
                    blueprint_id = table.Column<long>(type: "INTEGER", nullable: false),
                    blueprint_type_id = table.Column<int>(type: "INTEGER", nullable: false),
                    output_location_id = table.Column<long>(type: "INTEGER", nullable: false),
                    runs = table.Column<int>(type: "INTEGER", nullable: false),
                    cost = table.Column<double>(type: "REAL", nullable: true),
                    licensed_runs = table.Column<int>(type: "INTEGER", nullable: true),
                    probability = table.Column<double>(type: "REAL", nullable: true),
                    product_type_id = table.Column<int>(type: "INTEGER", nullable: true),
                    status = table.Column<int>(type: "INTEGER", nullable: false),
                    duration = table.Column<int>(type: "INTEGER", nullable: false),
                    start_date = table.Column<string>(type: "TEXT", nullable: false),
                    end_date = table.Column<string>(type: "TEXT", nullable: false),
                    pause_date = table.Column<string>(type: "TEXT", nullable: true),
                    completed_date = table.Column<string>(type: "TEXT", nullable: true),
                    completed_character_id = table.Column<int>(type: "INTEGER", nullable: true),
                    successful_runs = table.Column<int>(type: "INTEGER", nullable: true),
                    blueprint_type_name = table.Column<string>(type: "TEXT", nullable: false),
                    product_type_name = table.Column<string>(type: "TEXT", nullable: false),
                    installer_name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_industry_jobs", x => x.job_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_character_blueprints_character_id",
                table: "character_blueprints",
                column: "character_id");

            migrationBuilder.CreateIndex(
                name: "IX_character_blueprints_character_id_type_id",
                table: "character_blueprints",
                columns: new[] { "character_id", "type_id" });

            migrationBuilder.CreateIndex(
                name: "IX_industry_jobs_installer_id",
                table: "industry_jobs",
                column: "installer_id");

            migrationBuilder.CreateIndex(
                name: "IX_industry_jobs_status_end_date",
                table: "industry_jobs",
                columns: new[] { "status", "end_date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "character_blueprints");

            migrationBuilder.DropTable(
                name: "industry_jobs");
        }
    }
}

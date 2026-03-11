using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketHistoryTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "market_history",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    RegionId = table.Column<long>(type: "INTEGER", nullable: false),
                    TypeId = table.Column<long>(type: "INTEGER", nullable: false),
                    EntryDate = table.Column<string>(type: "TEXT", nullable: false),
                    Average = table.Column<double>(type: "REAL", nullable: false),
                    Highest = table.Column<double>(type: "REAL", nullable: false),
                    Lowest = table.Column<double>(type: "REAL", nullable: false),
                    OrderCount = table.Column<long>(type: "INTEGER", nullable: false),
                    Volume = table.Column<long>(type: "INTEGER", nullable: false),
                    FetchedAt = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_history", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_market_history_RegionId_TypeId",
                table: "market_history",
                columns: new[] { "RegionId", "TypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_market_history_RegionId_TypeId_EntryDate",
                table: "market_history",
                columns: new[] { "RegionId", "TypeId", "EntryDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "market_history");
        }
    }
}

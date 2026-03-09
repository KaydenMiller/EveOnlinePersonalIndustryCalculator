using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddStructureMarketAggregate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "structure_markets",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false),
                    StructureName = table.Column<string>(type: "TEXT", nullable: false),
                    SyncedAt = table.Column<string>(type: "TEXT", nullable: false),
                    TotalOrderCount = table.Column<int>(type: "INTEGER", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_structure_markets", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "market_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StructureId = table.Column<long>(type: "INTEGER", nullable: false),
                    TypeId = table.Column<long>(type: "INTEGER", nullable: false),
                    TypeName = table.Column<string>(type: "TEXT", nullable: false),
                    category_path = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_market_items_structure_markets_StructureId",
                        column: x => x.StructureId,
                        principalTable: "structure_markets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "order_infos",
                columns: table => new
                {
                    id = table.Column<long>(type: "INTEGER", nullable: false),
                    MarketItemId = table.Column<int>(type: "INTEGER", nullable: false),
                    IsBuyOrder = table.Column<bool>(type: "INTEGER", nullable: false),
                    Price = table.Column<double>(type: "REAL", nullable: false),
                    VolumeRemaining = table.Column<long>(type: "INTEGER", nullable: false),
                    VolumeTotal = table.Column<long>(type: "INTEGER", nullable: false),
                    Duration = table.Column<int>(type: "INTEGER", nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    LocationId = table.Column<long>(type: "INTEGER", nullable: false),
                    Range = table.Column<string>(type: "TEXT", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_infos", x => x.id);
                    table.ForeignKey(
                        name: "FK_order_infos_market_items_MarketItemId",
                        column: x => x.MarketItemId,
                        principalTable: "market_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_market_items_StructureId",
                table: "market_items",
                column: "StructureId");

            migrationBuilder.CreateIndex(
                name: "IX_order_infos_MarketItemId",
                table: "order_infos",
                column: "MarketItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "order_infos");

            migrationBuilder.DropTable(
                name: "market_items");

            migrationBuilder.DropTable(
                name: "structure_markets");
        }
    }
}

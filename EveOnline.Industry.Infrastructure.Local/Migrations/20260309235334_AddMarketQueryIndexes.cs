using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketQueryIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_order_infos_MarketItemId",
                table: "order_infos");

            migrationBuilder.DropIndex(
                name: "IX_market_items_StructureId",
                table: "market_items");

            migrationBuilder.CreateIndex(
                name: "IX_order_infos_MarketItemId_IsBuyOrder",
                table: "order_infos",
                columns: new[] { "MarketItemId", "IsBuyOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_market_items_StructureId_TypeId",
                table: "market_items",
                columns: new[] { "StructureId", "TypeId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_order_infos_MarketItemId_IsBuyOrder",
                table: "order_infos");

            migrationBuilder.DropIndex(
                name: "IX_market_items_StructureId_TypeId",
                table: "market_items");

            migrationBuilder.CreateIndex(
                name: "IX_order_infos_MarketItemId",
                table: "order_infos",
                column: "MarketItemId");

            migrationBuilder.CreateIndex(
                name: "IX_market_items_StructureId",
                table: "market_items",
                column: "StructureId");
        }
    }
}

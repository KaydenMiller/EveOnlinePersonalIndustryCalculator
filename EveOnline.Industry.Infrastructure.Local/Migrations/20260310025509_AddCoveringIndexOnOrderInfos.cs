using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddCoveringIndexOnOrderInfos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_order_infos_MarketItemId_IsBuyOrder",
                table: "order_infos");

            migrationBuilder.CreateIndex(
                name: "IX_order_infos_MarketItemId_IsBuyOrder_Price_VolumeRemaining",
                table: "order_infos",
                columns: new[] { "MarketItemId", "IsBuyOrder", "Price", "VolumeRemaining" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_order_infos_MarketItemId_IsBuyOrder_Price_VolumeRemaining",
                table: "order_infos");

            migrationBuilder.CreateIndex(
                name: "IX_order_infos_MarketItemId_IsBuyOrder",
                table: "order_infos",
                columns: new[] { "MarketItemId", "IsBuyOrder" });
        }
    }
}

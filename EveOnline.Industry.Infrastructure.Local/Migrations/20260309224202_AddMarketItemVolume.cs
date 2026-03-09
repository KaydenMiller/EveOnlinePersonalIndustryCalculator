using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EveOnline.Industry.Infrastructure.Local.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketItemVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Volume",
                table: "market_items",
                type: "REAL",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Volume",
                table: "market_items");
        }
    }
}

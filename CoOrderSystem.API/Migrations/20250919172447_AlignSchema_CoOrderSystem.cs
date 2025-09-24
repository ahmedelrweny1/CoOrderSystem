using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CoOrderSystem.API.Migrations
{
    /// <inheritdoc />
    public partial class AlignSchema_CoOrderSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ExternalOrders_ExternalSystemId",
                table: "ExternalOrders");

            migrationBuilder.DropColumn(
                name: "OrderId",
                table: "ExternalOrders");

            migrationBuilder.AddColumn<string>(
                name: "OrderNumber",
                table: "Orders",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountPercentage",
                table: "OrderItems",
                type: "decimal(5,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Products_SKU",
                table: "Products",
                column: "SKU",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExternalOrders_ExternalSystemId_ExternalOrderKey",
                table: "ExternalOrders",
                columns: new[] { "ExternalSystemId", "ExternalOrderKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_SKU",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_ExternalOrders_ExternalSystemId_ExternalOrderKey",
                table: "ExternalOrders");

            migrationBuilder.DropColumn(
                name: "OrderNumber",
                table: "Orders");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountPercentage",
                table: "OrderItems",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OrderId",
                table: "ExternalOrders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExternalOrders_ExternalSystemId",
                table: "ExternalOrders",
                column: "ExternalSystemId");
        }
    }
}

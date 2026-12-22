using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000016_AddNonNegativeProductStockConstraint")]
public sealed class AddNonNegativeProductStockConstraint : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.AddCheckConstraint(
            name: "CK_Products_StockQuantity_NonNegative",
            table: "Products",
            sql: "[StockQuantity] >= 0");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropCheckConstraint(
            name: "CK_Products_StockQuantity_NonNegative",
            table: "Products");
}

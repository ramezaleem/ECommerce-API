using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000009_AddCatalogPerformanceIndexes")]
public sealed class AddCatalogPerformanceIndexes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(name: "IX_Products_Active_Price", table: "Products", columns: new[] { "IsActive", "Price", "Id" });
        migrationBuilder.CreateIndex(name: "IX_Products_Active_Name", table: "Products", columns: new[] { "IsActive", "Name", "Id" });
        migrationBuilder.CreateIndex(name: "IX_Products_Active_Stock", table: "Products", columns: new[] { "IsActive", "StockQuantity", "Id" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Products_Active_Price", table: "Products");
        migrationBuilder.DropIndex(name: "IX_Products_Active_Name", table: "Products");
        migrationBuilder.DropIndex(name: "IX_Products_Active_Stock", table: "Products");
    }
}

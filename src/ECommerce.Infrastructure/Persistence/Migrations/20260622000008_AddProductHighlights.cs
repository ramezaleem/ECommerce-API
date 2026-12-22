using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000008_AddProductHighlights")]
public sealed class AddProductHighlights : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(name: "IsFeatured", table: "Products", type: "bit", nullable: false, defaultValue: false);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "CreatedAtUtc", table: "Products", type: "datetimeoffset", nullable: false, defaultValueSql: "SYSUTCDATETIME()");
        migrationBuilder.CreateIndex(name: "IX_Products_Active_CreatedAtUtc", table: "Products", columns: new[] { "IsActive", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_Products_Active_Featured_CreatedAtUtc", table: "Products", columns: new[] { "IsActive", "IsFeatured", "CreatedAtUtc" });
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Products_Active_CreatedAtUtc", table: "Products");
        migrationBuilder.DropIndex(name: "IX_Products_Active_Featured_CreatedAtUtc", table: "Products");
        migrationBuilder.DropColumn(name: "CreatedAtUtc", table: "Products");
        migrationBuilder.DropColumn(name: "IsFeatured", table: "Products");
    }
}

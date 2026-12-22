using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000006_CreateCategories")]
public sealed class CreateCategories : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "Categories", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            Slug = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
            Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
            DisplayOrder = table.Column<int>(type: "int", nullable: false),
            IsActive = table.Column<bool>(type: "bit", nullable: false)
        }, constraints: table => table.PrimaryKey("PK_Categories", x => x.Id));
        migrationBuilder.CreateIndex(name: "UX_Categories_Slug", table: "Categories", column: "Slug", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Categories_IsActive_DisplayOrder", table: "Categories", columns: new[] { "IsActive", "DisplayOrder" });
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Categories");
}

using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000011_CreateWishlistItems")]
public sealed class CreateWishlistItems : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "WishlistItems", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            AddedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_WishlistItems", x => x.Id);
            table.ForeignKey("FK_WishlistItems_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Cascade);
            table.ForeignKey("FK_WishlistItems_UserAccounts_UserAccountId", x => x.UserAccountId, "UserAccounts", "Id", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateIndex(name: "UX_WishlistItems_User_Product", table: "WishlistItems", columns: new[] { "UserAccountId", "ProductId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_WishlistItems_UserAccountId_AddedAtUtc", table: "WishlistItems", columns: new[] { "UserAccountId", "AddedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_WishlistItems_ProductId", table: "WishlistItems", column: "ProductId");
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("WishlistItems");
}

using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000010_CreateShoppingCarts")]
public sealed class CreateShoppingCarts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "ShoppingCarts", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_ShoppingCarts", x => x.Id);
            table.ForeignKey("FK_ShoppingCarts_UserAccounts_UserAccountId", x => x.UserAccountId, "UserAccounts", "Id", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateTable(name: "ShoppingCartItems", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            CartId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Quantity = table.Column<int>(type: "int", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_ShoppingCartItems", x => x.Id);
            table.ForeignKey("FK_ShoppingCartItems_ShoppingCarts_CartId", x => x.CartId, "ShoppingCarts", "Id", onDelete: ReferentialAction.Cascade);
            table.ForeignKey("FK_ShoppingCartItems_Products_ProductId", x => x.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
        });
        migrationBuilder.CreateIndex(name: "UX_ShoppingCarts_UserAccountId", table: "ShoppingCarts", column: "UserAccountId", unique: true);
        migrationBuilder.CreateIndex(name: "UX_ShoppingCartItems_Cart_Product", table: "ShoppingCartItems", columns: new[] { "CartId", "ProductId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_ShoppingCartItems_ProductId", table: "ShoppingCartItems", column: "ProductId");
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("ShoppingCartItems");
        migrationBuilder.DropTable("ShoppingCarts");
    }
}

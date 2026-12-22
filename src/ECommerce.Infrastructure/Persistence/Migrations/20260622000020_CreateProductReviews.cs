using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000020_CreateProductReviews")]
public sealed class CreateProductReviews : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductReviews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Rating = table.Column<int>(type: "int", nullable: false),
                Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductReviews", item => item.Id);
                table.CheckConstraint("CK_ProductReviews_Rating_Range", "[Rating] BETWEEN 1 AND 5");
                table.ForeignKey("FK_ProductReviews_Products_ProductId", item => item.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ProductReviews_UserAccounts_UserId", item => item.UserId, "UserAccounts", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ProductReviews_Orders_OrderId", item => item.OrderId, "Orders", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "IX_ProductReviews_OrderId", table: "ProductReviews", column: "OrderId");
        migrationBuilder.CreateIndex(name: "IX_ProductReviews_Product_CreatedAtUtc", table: "ProductReviews", columns: new[] { "ProductId", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "UX_ProductReviews_User_Product", table: "ProductReviews", columns: new[] { "UserId", "ProductId" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("ProductReviews");
}

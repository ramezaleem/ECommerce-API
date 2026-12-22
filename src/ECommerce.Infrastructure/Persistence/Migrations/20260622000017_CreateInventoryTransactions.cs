using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000017_CreateInventoryTransactions")]
public sealed class CreateInventoryTransactions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "InventoryTransactions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                QuantityDelta = table.Column<int>(type: "int", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InventoryTransactions", item => item.Id);
                table.CheckConstraint("CK_InventoryTransactions_QuantityDelta_NonZero", "[QuantityDelta] <> 0");
                table.ForeignKey("FK_InventoryTransactions_Orders_OrderId", item => item.OrderId, "Orders", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_InventoryTransactions_Products_ProductId", item => item.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_InventoryTransactions_UserAccounts_ActorUserId", item => item.ActorUserId, "UserAccounts", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InventoryTransactions_Product_CreatedAtUtc",
            table: "InventoryTransactions",
            columns: new[] { "ProductId", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(
            name: "IX_InventoryTransactions_ActorUserId",
            table: "InventoryTransactions",
            column: "ActorUserId");
        migrationBuilder.CreateIndex(
            name: "IX_InventoryTransactions_OrderId",
            table: "InventoryTransactions",
            column: "OrderId");
        migrationBuilder.CreateIndex(
            name: "UX_InventoryTransactions_Order_Product_Reason",
            table: "InventoryTransactions",
            columns: new[] { "OrderId", "ProductId", "Reason" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("InventoryTransactions");
}

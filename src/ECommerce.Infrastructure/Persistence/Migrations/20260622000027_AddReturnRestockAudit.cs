using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000027_AddReturnRestockAudit")]
public sealed class AddReturnRestockAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "ReturnRequestId", table: "InventoryTransactions", type: "uniqueidentifier", nullable: true);
        migrationBuilder.DropIndex(name: "UX_InventoryTransactions_Order_Product_Reason", table: "InventoryTransactions");
        migrationBuilder.CreateIndex(name: "UX_InventoryTransactions_Order_Product_Reason", table: "InventoryTransactions", columns: new[] { "OrderId", "ProductId", "Reason", "ReturnRequestId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_InventoryTransactions_ReturnRequestId", table: "InventoryTransactions", column: "ReturnRequestId");
        migrationBuilder.AddCheckConstraint(name: "CK_InventoryTransactions_ReturnRequest_Reason", table: "InventoryTransactions", sql: "([Reason] = 'ReturnRestock' AND [ReturnRequestId] IS NOT NULL AND [QuantityDelta] > 0) OR ([Reason] <> 'ReturnRestock' AND [ReturnRequestId] IS NULL)");
        migrationBuilder.AddForeignKey(name: "FK_InventoryTransactions_ReturnRequests_ReturnRequestId", table: "InventoryTransactions", column: "ReturnRequestId", principalTable: "ReturnRequests", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_InventoryTransactions_ReturnRequests_ReturnRequestId", table: "InventoryTransactions");
        migrationBuilder.DropIndex(name: "UX_InventoryTransactions_Order_Product_Reason", table: "InventoryTransactions");
        migrationBuilder.DropIndex(name: "IX_InventoryTransactions_ReturnRequestId", table: "InventoryTransactions");
        migrationBuilder.DropCheckConstraint(name: "CK_InventoryTransactions_ReturnRequest_Reason", table: "InventoryTransactions");
        migrationBuilder.DropColumn(name: "ReturnRequestId", table: "InventoryTransactions");
        migrationBuilder.CreateIndex(name: "UX_InventoryTransactions_Order_Product_Reason", table: "InventoryTransactions", columns: new[] { "OrderId", "ProductId", "Reason" }, unique: true);
    }
}

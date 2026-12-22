using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000025_EnforceReturnItemOrderConsistency")]
public sealed class EnforceReturnItemOrderConsistency : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "OrderId", table: "ReturnRequestItems", type: "uniqueidentifier", nullable: true);
        migrationBuilder.Sql("UPDATE item SET item.OrderId = request.OrderId FROM ReturnRequestItems item INNER JOIN ReturnRequests request ON request.Id = item.ReturnRequestId");
        migrationBuilder.AlterColumn<Guid>(name: "OrderId", table: "ReturnRequestItems", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);

        migrationBuilder.DropForeignKey(name: "FK_ReturnRequestItems_OrderItems_OrderItemId", table: "ReturnRequestItems");
        migrationBuilder.DropForeignKey(name: "FK_ReturnRequestItems_ReturnRequests_ReturnRequestId", table: "ReturnRequestItems");
        migrationBuilder.AddUniqueConstraint(name: "AK_OrderItems_Order_Id", table: "OrderItems", columns: new[] { "OrderId", "Id" });
        migrationBuilder.AddUniqueConstraint(name: "AK_ReturnRequests_Id_Order", table: "ReturnRequests", columns: new[] { "Id", "OrderId" });
        migrationBuilder.CreateIndex(name: "IX_ReturnRequestItems_Order_OrderItem", table: "ReturnRequestItems", columns: new[] { "OrderId", "OrderItemId" });
        migrationBuilder.AddForeignKey(name: "FK_ReturnRequestItems_OrderItems_OrderId_OrderItemId", table: "ReturnRequestItems", columns: new[] { "OrderId", "OrderItemId" }, principalTable: "OrderItems", principalColumns: new[] { "OrderId", "Id" }, onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_ReturnRequestItems_ReturnRequests_ReturnRequestId_OrderId", table: "ReturnRequestItems", columns: new[] { "ReturnRequestId", "OrderId" }, principalTable: "ReturnRequests", principalColumns: new[] { "Id", "OrderId" }, onDelete: ReferentialAction.Cascade);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_ReturnRequestItems_OrderItems_OrderId_OrderItemId", table: "ReturnRequestItems");
        migrationBuilder.DropForeignKey(name: "FK_ReturnRequestItems_ReturnRequests_ReturnRequestId_OrderId", table: "ReturnRequestItems");
        migrationBuilder.DropIndex(name: "IX_ReturnRequestItems_Order_OrderItem", table: "ReturnRequestItems");
        migrationBuilder.DropUniqueConstraint(name: "AK_OrderItems_Order_Id", table: "OrderItems");
        migrationBuilder.DropUniqueConstraint(name: "AK_ReturnRequests_Id_Order", table: "ReturnRequests");
        migrationBuilder.AddForeignKey(name: "FK_ReturnRequestItems_OrderItems_OrderItemId", table: "ReturnRequestItems", column: "OrderItemId", principalTable: "OrderItems", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(name: "FK_ReturnRequestItems_ReturnRequests_ReturnRequestId", table: "ReturnRequestItems", column: "ReturnRequestId", principalTable: "ReturnRequests", principalColumn: "Id", onDelete: ReferentialAction.Cascade);
        migrationBuilder.DropColumn(name: "OrderId", table: "ReturnRequestItems");
    }
}

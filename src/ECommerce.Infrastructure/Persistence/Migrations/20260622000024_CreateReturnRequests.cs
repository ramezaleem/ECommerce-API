using ECommerce.Domain.Orders;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000024_CreateReturnRequests")]
public sealed class CreateReturnRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ReturnRequests",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: nameof(ReturnRequestStatus.Pending)),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReturnRequests", item => item.Id);
                table.CheckConstraint("CK_ReturnRequests_Status_Valid", "[Status] IN ('Pending', 'Approved', 'Rejected', 'Completed')");
                table.ForeignKey("FK_ReturnRequests_Orders_OrderId", item => item.OrderId, "Orders", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ReturnRequests_UserAccounts_UserId", item => item.UserId, "UserAccounts", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ReturnRequestItems",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ReturnRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProductName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReturnRequestItems", item => item.Id);
                table.CheckConstraint("CK_ReturnRequestItems_Quantity_Positive", "[Quantity] > 0");
                table.CheckConstraint("CK_ReturnRequestItems_UnitPrice_Positive", "[UnitPrice] > 0");
                table.ForeignKey("FK_ReturnRequestItems_OrderItems_OrderItemId", item => item.OrderItemId, "OrderItems", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ReturnRequestItems_Products_ProductId", item => item.ProductId, "Products", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ReturnRequestItems_ReturnRequests_ReturnRequestId", item => item.ReturnRequestId, "ReturnRequests", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(name: "IX_ReturnRequests_Order_Status_CreatedAtUtc", table: "ReturnRequests", columns: new[] { "OrderId", "Status", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_ReturnRequests_User_CreatedAtUtc", table: "ReturnRequests", columns: new[] { "UserId", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_ReturnRequestItems_OrderItemId", table: "ReturnRequestItems", column: "OrderItemId");
        migrationBuilder.CreateIndex(name: "UX_ReturnRequestItems_Request_OrderItem", table: "ReturnRequestItems", columns: new[] { "ReturnRequestId", "OrderItemId" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("ReturnRequestItems");
        migrationBuilder.DropTable("ReturnRequests");
    }
}

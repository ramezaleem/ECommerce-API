using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000013_CreateOrderStatusHistory")]
public sealed class CreateOrderStatusHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OrderStatusHistory",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FromStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                ToStatus = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Sequence = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderStatusHistory", item => item.Id);
                table.ForeignKey("FK_OrderStatusHistory_Orders_OrderId", item => item.OrderId, "Orders", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.Sql(
            "INSERT INTO [OrderStatusHistory] ([Id], [OrderId], [FromStatus], [ToStatus], [ChangedAtUtc], [Sequence]) " +
            "SELECT NEWID(), [Id], NULL, [Status], [UpdatedAtUtc], 1 FROM [Orders];");

        migrationBuilder.CreateIndex(
            name: "IX_OrderStatusHistory_Order_ChangedAtUtc",
            table: "OrderStatusHistory",
            columns: new[] { "OrderId", "ChangedAtUtc" });
        migrationBuilder.CreateIndex(
            name: "UX_OrderStatusHistory_Order_Sequence",
            table: "OrderStatusHistory",
            columns: new[] { "OrderId", "Sequence" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("OrderStatusHistory");
}

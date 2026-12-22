using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000019_CreateCouponUsages")]
public sealed class CreateCouponUsages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CouponUsages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CouponId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CodeSnapshot = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                UsedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                ReleasedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CouponUsages", item => item.Id);
                table.CheckConstraint("CK_CouponUsages_DiscountAmount_NonNegative", "[DiscountAmount] >= 0");
                table.ForeignKey("FK_CouponUsages_Coupons_CouponId", item => item.CouponId, "Coupons", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_CouponUsages_Orders_OrderId", item => item.OrderId, "Orders", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_CouponUsages_UserAccounts_UserId", item => item.UserId, "UserAccounts", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "UX_CouponUsages_OrderId", table: "CouponUsages", column: "OrderId", unique: true);
        migrationBuilder.CreateIndex(name: "IX_CouponUsages_Coupon_UsedAtUtc", table: "CouponUsages", columns: new[] { "CouponId", "UsedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_CouponUsages_UserId", table: "CouponUsages", column: "UserId");
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("CouponUsages");
}

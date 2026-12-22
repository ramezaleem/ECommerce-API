using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000018_CreateCoupons")]
public sealed class CreateCoupons : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Coupons",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                DiscountKind = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                DiscountValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                ValidFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ValidUntilUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                MinimumOrderSubtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                MaximumRedemptions = table.Column<int>(type: "int", nullable: true),
                RedemptionCount = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Coupons", item => item.Id);
                table.CheckConstraint("CK_Coupons_DiscountValue_Positive", "[DiscountValue] > 0");
                table.CheckConstraint("CK_Coupons_MinimumSubtotal_NonNegative", "[MinimumOrderSubtotal] >= 0");
                table.CheckConstraint("CK_Coupons_RedemptionCounts_NonNegative", "[RedemptionCount] >= 0 AND ([MaximumRedemptions] IS NULL OR [MaximumRedemptions] > 0)");
                table.CheckConstraint("CK_Coupons_DiscountKind_Valid", "[DiscountKind] IN ('FixedAmount', 'Percentage')");
                table.CheckConstraint("CK_Coupons_Percentage_Range", "[DiscountKind] <> 'Percentage' OR [DiscountValue] <= 100");
                table.CheckConstraint("CK_Coupons_ValidityWindow", "[ValidFromUtc] IS NULL OR [ValidUntilUtc] IS NULL OR [ValidUntilUtc] > [ValidFromUtc]");
            });

        migrationBuilder.CreateIndex(name: "UX_Coupons_Code", table: "Coupons", column: "Code", unique: true);
        migrationBuilder.CreateIndex(name: "IX_Coupons_Active_ValidUntilUtc", table: "Coupons", columns: new[] { "IsActive", "ValidUntilUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("Coupons");
}

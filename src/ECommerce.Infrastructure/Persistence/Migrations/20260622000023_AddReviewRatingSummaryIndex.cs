using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000023_AddReviewRatingSummaryIndex")]
public sealed class AddReviewRatingSummaryIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateIndex(
            name: "IX_ProductReviews_Product_Status_Rating",
            table: "ProductReviews",
            columns: new[] { "ProductId", "ModerationStatus", "Rating" });

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropIndex(name: "IX_ProductReviews_Product_Status_Rating", table: "ProductReviews");
}

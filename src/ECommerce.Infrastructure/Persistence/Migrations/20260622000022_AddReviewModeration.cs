using ECommerce.Domain.Catalog;
using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000022_AddReviewModeration")]
public sealed class AddReviewModeration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "ModerationStatus", table: "ProductReviews", type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: nameof(ReviewModerationStatus.Pending));
        migrationBuilder.AddColumn<Guid>(name: "ModeratorUserId", table: "ProductReviews", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "ModeratedAtUtc", table: "ProductReviews", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<string>(name: "ModerationNote", table: "ProductReviews", type: "nvarchar(500)", maxLength: 500, nullable: true);
        migrationBuilder.AddCheckConstraint(name: "CK_ProductReviews_ModerationStatus_Valid", table: "ProductReviews", sql: "[ModerationStatus] IN ('Pending', 'Approved', 'Rejected')");
        migrationBuilder.CreateIndex(name: "IX_ProductReviews_Status_CreatedAtUtc", table: "ProductReviews", columns: new[] { "ModerationStatus", "CreatedAtUtc" });
        migrationBuilder.CreateIndex(name: "IX_ProductReviews_ModeratorUserId", table: "ProductReviews", column: "ModeratorUserId");
        migrationBuilder.AddForeignKey(name: "FK_ProductReviews_UserAccounts_ModeratorUserId", table: "ProductReviews", column: "ModeratorUserId", principalTable: "UserAccounts", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_ProductReviews_UserAccounts_ModeratorUserId", table: "ProductReviews");
        migrationBuilder.DropIndex(name: "IX_ProductReviews_Status_CreatedAtUtc", table: "ProductReviews");
        migrationBuilder.DropIndex(name: "IX_ProductReviews_ModeratorUserId", table: "ProductReviews");
        migrationBuilder.DropCheckConstraint(name: "CK_ProductReviews_ModerationStatus_Valid", table: "ProductReviews");
        migrationBuilder.DropColumn(name: "ModerationStatus", table: "ProductReviews");
        migrationBuilder.DropColumn(name: "ModeratorUserId", table: "ProductReviews");
        migrationBuilder.DropColumn(name: "ModeratedAtUtc", table: "ProductReviews");
        migrationBuilder.DropColumn(name: "ModerationNote", table: "ProductReviews");
    }
}

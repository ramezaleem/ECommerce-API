using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000021_AddProductReviewConcurrencyToken")]
public sealed class AddProductReviewConcurrencyToken : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "Version", table: "ProductReviews", type: "uniqueidentifier", nullable: true);
        migrationBuilder.Sql("UPDATE [ProductReviews] SET [Version] = NEWID() WHERE [Version] IS NULL");
        migrationBuilder.AlterColumn<Guid>(name: "Version", table: "ProductReviews", type: "uniqueidentifier", nullable: false, oldClrType: typeof(Guid), oldType: "uniqueidentifier", oldNullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "Version", table: "ProductReviews");
}

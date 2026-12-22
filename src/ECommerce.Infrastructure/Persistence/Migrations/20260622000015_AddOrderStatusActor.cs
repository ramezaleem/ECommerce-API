using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000015_AddOrderStatusActor")]
public sealed class AddOrderStatusActor : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ChangedByUserId",
            table: "OrderStatusHistory",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_OrderStatusHistory_ChangedByUserId",
            table: "OrderStatusHistory",
            column: "ChangedByUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_OrderStatusHistory_UserAccounts_ChangedByUserId",
            table: "OrderStatusHistory",
            column: "ChangedByUserId",
            principalTable: "UserAccounts",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_OrderStatusHistory_UserAccounts_ChangedByUserId", "OrderStatusHistory");
        migrationBuilder.DropIndex("IX_OrderStatusHistory_ChangedByUserId", "OrderStatusHistory");
        migrationBuilder.DropColumn("ChangedByUserId", "OrderStatusHistory");
    }
}

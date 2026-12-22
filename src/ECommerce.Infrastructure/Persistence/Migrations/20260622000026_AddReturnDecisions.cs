using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000026_AddReturnDecisions")]
public sealed class AddReturnDecisions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(name: "DecidedByUserId", table: "ReturnRequests", type: "uniqueidentifier", nullable: true);
        migrationBuilder.AddColumn<DateTimeOffset>(name: "DecidedAtUtc", table: "ReturnRequests", type: "datetimeoffset", nullable: true);
        migrationBuilder.AddColumn<string>(name: "DecisionNote", table: "ReturnRequests", type: "nvarchar(1000)", maxLength: 1000, nullable: true);
        migrationBuilder.AddCheckConstraint(name: "CK_ReturnRequests_Decision_Fields", table: "ReturnRequests", sql: "([Status] = 'Pending' AND [DecidedByUserId] IS NULL AND [DecidedAtUtc] IS NULL) OR ([Status] <> 'Pending' AND [DecidedByUserId] IS NOT NULL AND [DecidedAtUtc] IS NOT NULL)");
        migrationBuilder.AddCheckConstraint(name: "CK_ReturnRequests_Rejection_Note", table: "ReturnRequests", sql: "[Status] <> 'Rejected' OR [DecisionNote] IS NOT NULL");
        migrationBuilder.CreateIndex(name: "IX_ReturnRequests_DecidedByUserId", table: "ReturnRequests", column: "DecidedByUserId");
        migrationBuilder.AddForeignKey(name: "FK_ReturnRequests_UserAccounts_DecidedByUserId", table: "ReturnRequests", column: "DecidedByUserId", principalTable: "UserAccounts", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_ReturnRequests_UserAccounts_DecidedByUserId", table: "ReturnRequests");
        migrationBuilder.DropIndex(name: "IX_ReturnRequests_DecidedByUserId", table: "ReturnRequests");
        migrationBuilder.DropCheckConstraint(name: "CK_ReturnRequests_Decision_Fields", table: "ReturnRequests");
        migrationBuilder.DropCheckConstraint(name: "CK_ReturnRequests_Rejection_Note", table: "ReturnRequests");
        migrationBuilder.DropColumn(name: "DecidedByUserId", table: "ReturnRequests");
        migrationBuilder.DropColumn(name: "DecidedAtUtc", table: "ReturnRequests");
        migrationBuilder.DropColumn(name: "DecisionNote", table: "ReturnRequests");
    }
}

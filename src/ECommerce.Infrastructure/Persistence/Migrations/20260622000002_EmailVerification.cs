using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000002_EmailVerification")]
public sealed class EmailVerification : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(name: "EmailVerifiedAtUtc", table: "UserAccounts", type: "datetimeoffset", nullable: true);
        migrationBuilder.CreateTable(name: "EmailVerificationTokens", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
            CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
            ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
        }, constraints: table => { table.PrimaryKey("PK_EmailVerificationTokens", x => x.Id); table.ForeignKey("FK_EmailVerificationTokens_UserAccounts_UserAccountId", x => x.UserAccountId, "UserAccounts", "Id", onDelete: ReferentialAction.Cascade); });
        migrationBuilder.CreateIndex("IX_EmailVerificationTokens_UserAccountId", "EmailVerificationTokens", "UserAccountId");
        migrationBuilder.CreateIndex("UX_EmailVerificationTokens_TokenHash", "EmailVerificationTokens", "TokenHash", unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder)
    { migrationBuilder.DropTable("EmailVerificationTokens"); migrationBuilder.DropColumn("EmailVerifiedAtUtc", "UserAccounts"); }
}

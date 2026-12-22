using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000005_CreateSavedPaymentMethods")]
public sealed class CreateSavedPaymentMethods : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "SavedPaymentMethods", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            Provider = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            ProviderMethodReference = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
            Brand = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
            Last4 = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
            ExpiryMonth = table.Column<int>(type: "int", nullable: false),
            ExpiryYear = table.Column<int>(type: "int", nullable: false),
            CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_SavedPaymentMethods", x => x.Id);
            table.ForeignKey("FK_SavedPaymentMethods_UserAccounts_UserAccountId", x => x.UserAccountId, "UserAccounts", "Id", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateIndex(name: "IX_SavedPaymentMethods_UserAccountId", table: "SavedPaymentMethods", column: "UserAccountId");
        migrationBuilder.CreateIndex(name: "UX_SavedPaymentMethods_User_Provider_Reference", table: "SavedPaymentMethods", columns: new[] { "UserAccountId", "Provider", "ProviderMethodReference" }, unique: true);
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("SavedPaymentMethods");
}

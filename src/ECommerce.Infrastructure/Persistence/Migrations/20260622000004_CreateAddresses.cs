using ECommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace ECommerce.Infrastructure.Persistence.Migrations;
[DbContext(typeof(ApplicationDbContext))]
[Migration("20260622000004_CreateAddresses")]
public sealed class CreateAddresses : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(name: "Addresses", columns: table => new
        {
            Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
            RecipientName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
            PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
            AddressLine1 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
            AddressLine2 = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
            City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
            StateOrProvince = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
            PostalCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
            CountryCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false)
        }, constraints: table =>
        {
            table.PrimaryKey("PK_Addresses", x => x.Id);
            table.ForeignKey("FK_Addresses_UserAccounts_UserAccountId", x => x.UserAccountId, "UserAccounts", "Id", onDelete: ReferentialAction.Cascade);
        });
        migrationBuilder.CreateIndex(name: "IX_Addresses_UserAccountId", table: "Addresses", column: "UserAccountId");
    }
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable("Addresses");
}

using Engineering_backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Engineering_backend.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261213172000_AdminNamesAndCancellations")]
public class AdminNamesAndCancellations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>("DisplayName", "AspNetUsers",
            type: "character varying(100)", maxLength: 100, nullable: true);
        migrationBuilder.Sql("""
            UPDATE "Requests" SET "ArchivedAt" = COALESCE("UpdatedAt", "CreatedAt")
            WHERE "ArchivedAt" IS NULL AND "Status" = 'Cancelled';
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("DisplayName", "AspNetUsers");
    }
}

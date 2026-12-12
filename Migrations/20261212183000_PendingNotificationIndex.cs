using Microsoft.EntityFrameworkCore.Migrations;

namespace Engineering_backend.Migrations;

public partial class PendingNotificationIndex : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_Requests_NotifyAfter",
            table: "Requests",
            column: "NotifyAfter",
            filter: "\"ArchivedAt\" IS NULL AND \"NotifyAfter\" IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_Requests_NotifyAfter", table: "Requests");
    }
}

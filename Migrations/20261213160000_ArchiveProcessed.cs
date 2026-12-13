using Engineering_backend.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Engineering_backend.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261213160000_ArchiveProcessed")]
public class ArchiveProcessed : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        UPDATE "Requests" SET "ArchivedAt" = COALESCE("UpdatedAt", "CreatedAt")
        WHERE "ArchivedAt" IS NULL AND "Status" IN ('Completed','Called','Answered');
        UPDATE "Requests" SET "Status" = 'Cancelled'
        WHERE "ArchivedAt" IS NOT NULL AND "Status" IN ('New','InProgress');
        """);

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Original archive dates and states cannot be inferred.
    }
}

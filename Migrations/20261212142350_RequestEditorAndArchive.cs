using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Engineering_backend.Migrations
{
    /// <inheritdoc />
    public partial class RequestEditorAndArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "Requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReplyHtml",
                table: "Requests",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "ReplyHtml",
                table: "Requests");
        }
    }
}

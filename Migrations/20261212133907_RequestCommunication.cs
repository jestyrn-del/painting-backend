using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Engineering_backend.Migrations
{
    /// <inheritdoc />
    public partial class RequestCommunication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NotifiedAt",
                table: "Requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "NotifyAfter",
                table: "Requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reply",
                table: "Requests",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NotifiedAt",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "NotifyAfter",
                table: "Requests");

            migrationBuilder.DropColumn(
                name: "Reply",
                table: "Requests");
        }
    }
}

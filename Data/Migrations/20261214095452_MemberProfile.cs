using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseTrackerServerApp.Data.Migrations
{
    /// <inheritdoc />
    public partial class MemberProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                schema: "dbo",
                table: "Users",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailChangeHash",
                schema: "dbo",
                table: "Users",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EmailCodeFailures",
                schema: "dbo",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EmailCodeSentAt",
                schema: "dbo",
                table: "Users",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PendingEmail",
                schema: "dbo",
                table: "Users",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DisplayName",
                schema: "dbo",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EmailChangeHash",
                schema: "dbo",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EmailCodeFailures",
                schema: "dbo",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EmailCodeSentAt",
                schema: "dbo",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "PendingEmail",
                schema: "dbo",
                table: "Users");
        }
    }
}

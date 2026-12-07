using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payments.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLockedProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LockedBy",
                schema: "payments",
                table: "outbox_messages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockedUntil",
                schema: "payments",
                table: "outbox_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LockedBy",
                schema: "payments",
                table: "inbox_messages",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockedUntil",
                schema: "payments",
                table: "inbox_messages",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LockedBy",
                schema: "payments",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "LockedUntil",
                schema: "payments",
                table: "outbox_messages");

            migrationBuilder.DropColumn(
                name: "LockedBy",
                schema: "payments",
                table: "inbox_messages");

            migrationBuilder.DropColumn(
                name: "LockedUntil",
                schema: "payments",
                table: "inbox_messages");
        }
    }
}

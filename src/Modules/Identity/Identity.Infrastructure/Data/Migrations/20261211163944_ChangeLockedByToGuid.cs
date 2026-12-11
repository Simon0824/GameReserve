using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Identity.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChangeLockedByToGuid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
                    migrationBuilder.Sql("""
                        UPDATE identity.outbox_messages
                        SET "LockedBy" = NULL;

                        ALTER TABLE identity.outbox_messages
                        ALTER COLUMN "LockedBy" TYPE uuid
                        USING "LockedBy"::uuid;
                        """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE identity.outbox_messages
                ALTER COLUMN "LockedBy" TYPE text
                USING "LockedBy"::text;
                """);
        }
    }
}

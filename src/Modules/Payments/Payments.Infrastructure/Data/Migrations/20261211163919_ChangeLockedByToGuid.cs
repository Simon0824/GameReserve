using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payments.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChangeLockedByToGuid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                                """
                    UPDATE payments.outbox_messages
                    SET "LockedBy" = NULL;

                    ALTER TABLE payments.outbox_messages
                    ALTER COLUMN "LockedBy" TYPE uuid
                    USING "LockedBy"::uuid;
                    """
            );

            migrationBuilder.Sql(
                                """
                    UPDATE payments.inbox_messages
                    SET "LockedBy" = NULL;

                    ALTER TABLE payments.inbox_messages
                    ALTER COLUMN "LockedBy" TYPE uuid
                    USING "LockedBy"::uuid;
                    """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE payments.outbox_messages
                ALTER COLUMN "LockedBy" TYPE text
                USING "LockedBy"::text;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE payments.inbox_messages
                ALTER COLUMN "LockedBy" TYPE text
                USING "LockedBy"::text;
                """);
        }
    }
}

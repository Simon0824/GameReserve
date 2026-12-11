using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reservations.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ChangeLockedByToGuid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                                """
                    UPDATE reservations.outbox_messages
                    SET "LockedBy" = NULL;

                    ALTER TABLE reservations.outbox_messages
                    ALTER COLUMN "LockedBy" TYPE uuid
                    USING "LockedBy"::uuid;
                    """
            );

            migrationBuilder.Sql(
                                """
                    UPDATE reservations.inbox_messages
                    SET "LockedBy" = NULL;

                    ALTER TABLE reservations.inbox_messages
                    ALTER COLUMN "LockedBy" TYPE uuid
                    USING "LockedBy"::uuid;
                    """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE reservations.outbox_messages
                ALTER COLUMN "LockedBy" TYPE text
                USING "LockedBy"::text;
                """);

            migrationBuilder.Sql("""
                ALTER TABLE reservations.inbox_messages
                ALTER COLUMN "LockedBy" TYPE text
                USING "LockedBy"::text;
                """);
        }
    }
}

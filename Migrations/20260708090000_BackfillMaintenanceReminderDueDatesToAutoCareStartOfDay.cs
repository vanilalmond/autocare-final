using AutoCare.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20260708090000_BackfillMaintenanceReminderDueDatesToAutoCareStartOfDay")]
public partial class BackfillMaintenanceReminderDueDatesToAutoCareStartOfDay
    : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Earlier MVC reminder creation stored date-only values at 00:00 UTC.
        // In AutoCare's Malaysia timezone, that is 08:00 on the selected date.
        // Convert only exact legacy UTC-midnight values to 00:00 Asia/Kuala_Lumpur
        // while preserving the date selected by the customer.
        migrationBuilder.Sql(
            """
            UPDATE maintenance_reminders
            SET "DueDate" = (
                (("DueDate" AT TIME ZONE 'UTC')::date)::timestamp
                AT TIME ZONE 'Asia/Kuala_Lumpur'
            )
            WHERE "DueDate" IS NOT NULL
              AND ("DueDate" AT TIME ZONE 'UTC')::time = TIME '00:00:00';
            """
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally no-op. After this migration, legacy and newly-created
        // reminders share the correct storage representation, so a safe
        // row-by-row reversal is not possible without corrupting new data.
    }
}

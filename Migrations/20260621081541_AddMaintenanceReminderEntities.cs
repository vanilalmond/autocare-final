using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceReminderEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "MileageUpdatedAt",
                table: "vehicles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OdometerReadingAtService",
                table: "service_bookings",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "maintenance_reminders",
                columns: table => new
                {
                    MaintenanceReminderId = table.Column<Guid>(type: "uuid", nullable: false),
                    VehicleId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "text", nullable: false),
                    RelatedBookingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DueDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DueMileage = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    UpcomingNotificationSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    OverdueNotificationSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<string>(type: "text", nullable: true),
                    CompletionNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_reminders", x => x.MaintenanceReminderId);
                    table.ForeignKey(
                        name: "FK_maintenance_reminders_AspNetUsers_CompletedByUserId",
                        column: x => x.CompletedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_reminders_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_reminders_service_bookings_RelatedBookingId",
                        column: x => x.RelatedBookingId,
                        principalTable: "service_bookings",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_maintenance_reminders_vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "vehicles",
                        principalColumn: "VehicleId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_reminders_CompletedByUserId",
                table: "maintenance_reminders",
                column: "CompletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_reminders_CreatedByUserId_CreatedAt",
                table: "maintenance_reminders",
                columns: new[] { "CreatedByUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_reminders_RelatedBookingId",
                table: "maintenance_reminders",
                column: "RelatedBookingId");

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_reminders_VehicleId_Status_DueDate",
                table: "maintenance_reminders",
                columns: new[] { "VehicleId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_reminders_VehicleId_Status_DueMileage",
                table: "maintenance_reminders",
                columns: new[] { "VehicleId", "Status", "DueMileage" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "maintenance_reminders");

            migrationBuilder.DropColumn(
                name: "MileageUpdatedAt",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "OdometerReadingAtService",
                table: "service_bookings");
        }
    }
}

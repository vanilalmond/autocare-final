using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingRescheduleRequestEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "booking_reschedule_requests",
                columns: table => new
                {
                    BookingRescheduleRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByCustomerUserId = table.Column<string>(type: "text", nullable: false),
                    RequestedAppointmentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CustomerReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AdminDecisionNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DecidedByAdminUserId = table.Column<string>(type: "text", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_booking_reschedule_requests", x => x.BookingRescheduleRequestId);
                    table.ForeignKey(
                        name: "FK_booking_reschedule_requests_AspNetUsers_DecidedByAdminUserId",
                        column: x => x.DecidedByAdminUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_booking_reschedule_requests_AspNetUsers_RequestedByCustomer~",
                        column: x => x.RequestedByCustomerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_booking_reschedule_requests_service_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "service_bookings",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_booking_reschedule_requests_BookingId_Status",
                table: "booking_reschedule_requests",
                columns: new[] { "BookingId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_booking_reschedule_requests_DecidedByAdminUserId",
                table: "booking_reschedule_requests",
                column: "DecidedByAdminUserId");

            migrationBuilder.CreateIndex(
                name: "IX_booking_reschedule_requests_RequestedByCustomerUserId_Creat~",
                table: "booking_reschedule_requests",
                columns: new[] { "RequestedByCustomerUserId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "booking_reschedule_requests");
        }
    }
}

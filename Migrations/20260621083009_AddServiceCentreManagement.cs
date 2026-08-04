using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceCentreManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ServiceCentreId",
                table: "service_bookings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "service_centres",
                columns: table => new
                {
                    ServiceCentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    AddressLine1 = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AddressLine2 = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    City = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    State = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Country = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ContactNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    OpeningTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    ClosingTime = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_centres", x => x.ServiceCentreId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_service_bookings_ServiceCentreId",
                table: "service_bookings",
                column: "ServiceCentreId");

            migrationBuilder.CreateIndex(
                name: "IX_service_centres_IsActive_City_Name",
                table: "service_centres",
                columns: new[] { "IsActive", "City", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_service_centres_Name",
                table: "service_centres",
                column: "Name");

            migrationBuilder.AddForeignKey(
                name: "FK_service_bookings_service_centres_ServiceCentreId",
                table: "service_bookings",
                column: "ServiceCentreId",
                principalTable: "service_centres",
                principalColumn: "ServiceCentreId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_service_bookings_service_centres_ServiceCentreId",
                table: "service_bookings");

            migrationBuilder.DropTable(
                name: "service_centres");

            migrationBuilder.DropIndex(
                name: "IX_service_bookings_ServiceCentreId",
                table: "service_bookings");

            migrationBuilder.DropColumn(
                name: "ServiceCentreId",
                table: "service_bookings");
        }
    }
}

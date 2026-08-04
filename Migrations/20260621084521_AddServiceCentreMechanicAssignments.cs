using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <inheritdoc />
    public partial class AddServiceCentreMechanicAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_centre_mechanic_assignments",
                columns: table => new
                {
                    ServiceCentreMechanicAssignmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    MechanicUserId = table.Column<string>(type: "text", nullable: false),
                    AssignedByAdminUserId = table.Column<string>(type: "text", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_centre_mechanic_assignments", x => x.ServiceCentreMechanicAssignmentId);
                    table.ForeignKey(
                        name: "FK_service_centre_mechanic_assignments_AspNetUsers_AssignedByA~",
                        column: x => x.AssignedByAdminUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_centre_mechanic_assignments_AspNetUsers_MechanicUse~",
                        column: x => x.MechanicUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_centre_mechanic_assignments_service_centres_Service~",
                        column: x => x.ServiceCentreId,
                        principalTable: "service_centres",
                        principalColumn: "ServiceCentreId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_service_centre_mechanic_assignments_AssignedByAdminUserId",
                table: "service_centre_mechanic_assignments",
                column: "AssignedByAdminUserId");

            migrationBuilder.CreateIndex(
                name: "IX_service_centre_mechanic_assignments_MechanicUserId",
                table: "service_centre_mechanic_assignments",
                column: "MechanicUserId");

            migrationBuilder.CreateIndex(
                name: "IX_service_centre_mechanic_assignments_ServiceCentreId_Mechani~",
                table: "service_centre_mechanic_assignments",
                columns: new[] { "ServiceCentreId", "MechanicUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_centre_mechanic_assignments");
        }
    }
}

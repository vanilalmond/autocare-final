using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <inheritdoc />
    public partial class AddAdditionalRepairRecommendationEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "additional_repair_recommendations",
                columns: table => new
                {
                    AdditionalRepairRecommendationId = table.Column<Guid>(type: "uuid", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedByMechanicUserId = table.Column<string>(type: "text", nullable: false),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    MechanicNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CustomerDecisionNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CustomerRespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    EstimatedTotalAmount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_additional_repair_recommendations", x => x.AdditionalRepairRecommendationId);
                    table.ForeignKey(
                        name: "FK_additional_repair_recommendations_AspNetUsers_CreatedByMech~",
                        column: x => x.CreatedByMechanicUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_additional_repair_recommendations_service_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "service_bookings",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "additional_repair_recommendation_items",
                columns: table => new
                {
                    AdditionalRepairRecommendationItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    AdditionalRepairRecommendationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    UnitEstimatedPrice = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    EstimatedLineTotal = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_additional_repair_recommendation_items", x => x.AdditionalRepairRecommendationItemId);
                    table.ForeignKey(
                        name: "FK_additional_repair_recommendation_items_additional_repair_re~",
                        column: x => x.AdditionalRepairRecommendationId,
                        principalTable: "additional_repair_recommendations",
                        principalColumn: "AdditionalRepairRecommendationId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_additional_repair_recommendation_items_AdditionalRepairReco~",
                table: "additional_repair_recommendation_items",
                column: "AdditionalRepairRecommendationId");

            migrationBuilder.CreateIndex(
                name: "IX_additional_repair_recommendations_BookingId_Status",
                table: "additional_repair_recommendations",
                columns: new[] { "BookingId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_additional_repair_recommendations_CreatedByMechanicUserId",
                table: "additional_repair_recommendations",
                column: "CreatedByMechanicUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "additional_repair_recommendation_items");

            migrationBuilder.DropTable(
                name: "additional_repair_recommendations");
        }
    }
}

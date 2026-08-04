using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <inheritdoc />
    public partial class AddRepairPartReservationTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PartId",
                table: "additional_repair_recommendation_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "parts",
                columns: table => new
                {
                    PartId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    UnitPrice = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    ReorderLevel = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parts", x => x.PartId);
                });

            migrationBuilder.CreateTable(
                name: "service_centre_inventories",
                columns: table => new
                {
                    ServiceCentreInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCentreId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityInStock = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ReservedQuantity = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_centre_inventories", x => x.ServiceCentreInventoryId);
                    table.ForeignKey(
                        name: "FK_service_centre_inventories_parts_PartId",
                        column: x => x.PartId,
                        principalTable: "parts",
                        principalColumn: "PartId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_centre_inventories_service_centres_ServiceCentreId",
                        column: x => x.ServiceCentreId,
                        principalTable: "service_centres",
                        principalColumn: "ServiceCentreId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "additional_repair_part_reservations",
                columns: table => new
                {
                    AdditionalRepairPartReservationId = table.Column<Guid>(type: "uuid", nullable: false),
                    AdditionalRepairRecommendationItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCentreInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityReserved = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeductedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_additional_repair_part_reservations", x => x.AdditionalRepairPartReservationId);
                    table.ForeignKey(
                        name: "FK_additional_repair_part_reservations_additional_repair_recom~",
                        column: x => x.AdditionalRepairRecommendationItemId,
                        principalTable: "additional_repair_recommendation_items",
                        principalColumn: "AdditionalRepairRecommendationItemId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_additional_repair_part_reservations_service_centre_inventor~",
                        column: x => x.ServiceCentreInventoryId,
                        principalTable: "service_centre_inventories",
                        principalColumn: "ServiceCentreInventoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_transactions",
                columns: table => new
                {
                    InventoryTransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCentreInventoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    TransactionType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    QuantityInStockChange = table.Column<int>(type: "integer", nullable: false),
                    ReservedQuantityChange = table.Column<int>(type: "integer", nullable: false),
                    QuantityInStockBefore = table.Column<int>(type: "integer", nullable: false),
                    QuantityInStockAfter = table.Column<int>(type: "integer", nullable: false),
                    ReservedQuantityBefore = table.Column<int>(type: "integer", nullable: false),
                    ReservedQuantityAfter = table.Column<int>(type: "integer", nullable: false),
                    BookingId = table.Column<Guid>(type: "uuid", nullable: true),
                    AdditionalRepairRecommendationId = table.Column<Guid>(type: "uuid", nullable: true),
                    PerformedByUserId = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_transactions", x => x.InventoryTransactionId);
                    table.ForeignKey(
                        name: "FK_inventory_transactions_AspNetUsers_PerformedByUserId",
                        column: x => x.PerformedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transactions_additional_repair_recommendations_Ad~",
                        column: x => x.AdditionalRepairRecommendationId,
                        principalTable: "additional_repair_recommendations",
                        principalColumn: "AdditionalRepairRecommendationId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transactions_service_bookings_BookingId",
                        column: x => x.BookingId,
                        principalTable: "service_bookings",
                        principalColumn: "BookingId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transactions_service_centre_inventories_ServiceCe~",
                        column: x => x.ServiceCentreInventoryId,
                        principalTable: "service_centre_inventories",
                        principalColumn: "ServiceCentreInventoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_additional_repair_recommendation_items_PartId",
                table: "additional_repair_recommendation_items",
                column: "PartId");

            migrationBuilder.CreateIndex(
                name: "IX_additional_repair_part_reservations_AdditionalRepairRecomme~",
                table: "additional_repair_part_reservations",
                column: "AdditionalRepairRecommendationItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_additional_repair_part_reservations_ServiceCentreInventoryI~",
                table: "additional_repair_part_reservations",
                columns: new[] { "ServiceCentreInventoryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transactions_AdditionalRepairRecommendationId",
                table: "inventory_transactions",
                column: "AdditionalRepairRecommendationId");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transactions_BookingId",
                table: "inventory_transactions",
                column: "BookingId");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transactions_PerformedByUserId",
                table: "inventory_transactions",
                column: "PerformedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transactions_ServiceCentreInventoryId_CreatedAt",
                table: "inventory_transactions",
                columns: new[] { "ServiceCentreInventoryId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transactions_TransactionType",
                table: "inventory_transactions",
                column: "TransactionType");

            migrationBuilder.CreateIndex(
                name: "IX_parts_Category",
                table: "parts",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_parts_IsActive_Name",
                table: "parts",
                columns: new[] { "IsActive", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_parts_PartNumber",
                table: "parts",
                column: "PartNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_centre_inventories_PartId",
                table: "service_centre_inventories",
                column: "PartId");

            migrationBuilder.CreateIndex(
                name: "IX_service_centre_inventories_ServiceCentreId_PartId",
                table: "service_centre_inventories",
                columns: new[] { "ServiceCentreId", "PartId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_service_centre_inventories_ServiceCentreId_UpdatedAt",
                table: "service_centre_inventories",
                columns: new[] { "ServiceCentreId", "UpdatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_additional_repair_recommendation_items_parts_PartId",
                table: "additional_repair_recommendation_items",
                column: "PartId",
                principalTable: "parts",
                principalColumn: "PartId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_additional_repair_recommendation_items_parts_PartId",
                table: "additional_repair_recommendation_items");

            migrationBuilder.DropTable(
                name: "additional_repair_part_reservations");

            migrationBuilder.DropTable(
                name: "inventory_transactions");

            migrationBuilder.DropTable(
                name: "service_centre_inventories");

            migrationBuilder.DropTable(
                name: "parts");

            migrationBuilder.DropIndex(
                name: "IX_additional_repair_recommendation_items_PartId",
                table: "additional_repair_recommendation_items");

            migrationBuilder.DropColumn(
                name: "PartId",
                table: "additional_repair_recommendation_items");
        }
    }
}

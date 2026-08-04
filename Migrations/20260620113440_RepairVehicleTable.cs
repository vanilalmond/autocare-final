using AutoCare.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoCare.Migrations
{
    /// <summary>
    /// Repairs databases that recorded AddVehicleEntity before its Up method
    /// contained the required vehicle-table DDL.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20260620113440_RepairVehicleTable")]
    public partial class RepairVehicleTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE IF NOT EXISTS vehicles
                (
                    "VehicleId" uuid NOT NULL,
                    "OwnerUserId" text NOT NULL,
                    "RegistrationNumber" character varying(20) NOT NULL,
                    "Vin" character varying(17) NULL,
                    "Manufacturer" character varying(80) NOT NULL,
                    "Model" character varying(80) NOT NULL,
                    "Variant" character varying(80) NULL,
                    "ModelYear" integer NULL,
                    "Colour" character varying(40) NULL,
                    "MileageKm" integer NULL,
                    "IsActive" boolean NOT NULL DEFAULT TRUE,
                    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    CONSTRAINT "PK_vehicles" PRIMARY KEY ("VehicleId"),
                    CONSTRAINT "FK_vehicles_AspNetUsers_OwnerUserId"
                        FOREIGN KEY ("OwnerUserId")
                        REFERENCES "AspNetUsers" ("Id")
                        ON DELETE RESTRICT
                );
                """
            );

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_vehicles_OwnerUserId"
                    ON vehicles ("OwnerUserId");
                """
            );

            migrationBuilder.Sql(
                """
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_vehicles_RegistrationNumber"
                    ON vehicles ("RegistrationNumber");
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // This is an idempotent repair migration. The original AddVehicleEntity
            // migration owns the vehicles table and remains responsible for its rollback.
        }
    }
}

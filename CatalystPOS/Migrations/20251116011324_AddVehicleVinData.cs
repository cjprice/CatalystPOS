using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalystPOS.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleVinData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VehicleVinData",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VehicleId = table.Column<long>(type: "INTEGER", nullable: false),
                    Make = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    Model = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    Year = table.Column<int>(type: "INTEGER", nullable: true),
                    Trim = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    BodyType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    EngineConfiguration = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    EngineCylinders = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    EngineSize = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: true),
                    EngineModel = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    DriveType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    Transmission = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    FuelType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    GVWR = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    PlantCountry = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    ManufacturerName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    Series = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    VehicleType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    Doors = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    BedType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    CabType = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    DecodedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleVinData", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VehicleVinData_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VehicleVinData_VehicleId",
                table: "VehicleVinData",
                column: "VehicleId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VehicleVinData");
        }
    }
}

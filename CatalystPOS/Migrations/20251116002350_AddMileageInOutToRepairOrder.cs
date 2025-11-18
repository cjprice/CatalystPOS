using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalystPOS.Migrations
{
    /// <inheritdoc />
    public partial class AddMileageInOutToRepairOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MileageIn",
                table: "RepairOrders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MileageOut",
                table: "RepairOrders",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MileageIn",
                table: "RepairOrders");

            migrationBuilder.DropColumn(
                name: "MileageOut",
                table: "RepairOrders");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalystPOS.Migrations
{
    /// <inheritdoc />
    public partial class AddBrandToRepairOrderItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "RepairOrderItems",
                type: "TEXT",
                maxLength: 128,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "RepairOrderItems");
        }
    }
}

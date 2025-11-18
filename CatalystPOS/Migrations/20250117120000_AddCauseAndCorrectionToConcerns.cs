using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalystPOS.Migrations
{
    /// <inheritdoc />
    public partial class AddCauseAndCorrectionToConcerns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Cause",
                table: "Concerns",
                type: "TEXT",
                maxLength: 512,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Correction",
                table: "Concerns",
                type: "TEXT",
                maxLength: 512,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Cause",
                table: "Concerns");

            migrationBuilder.DropColumn(
                name: "Correction",
                table: "Concerns");
        }
    }
}


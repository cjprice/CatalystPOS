using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalystPOS.Migrations
{
    /// <inheritdoc />
    public partial class UpdateEmployeeRoleToEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // First, create a temporary column to store the enum values
            migrationBuilder.AddColumn<int>(
                name: "RoleTemp",
                table: "Employees",
                type: "INTEGER",
                nullable: true);

            // Convert existing string roles to enum values
            migrationBuilder.Sql(@"
                UPDATE Employees
                SET RoleTemp = CASE 
                    WHEN Role = 'Admin' THEN 0
                    WHEN Role = 'Tech' THEN 1
                    WHEN Role = 'ServiceAdvisor' THEN 2
                    ELSE NULL
                END
            ");

            // Drop the old column
            migrationBuilder.DropColumn(
                name: "Role",
                table: "Employees");

            // Rename the temporary column
            migrationBuilder.RenameColumn(
                name: "RoleTemp",
                table: "Employees",
                newName: "Role");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Create a temporary column to store the string values
            migrationBuilder.AddColumn<string>(
                name: "RoleTemp",
                table: "Employees",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            // Convert enum values back to strings
            migrationBuilder.Sql(@"
                UPDATE Employees
                SET RoleTemp = CASE 
                    WHEN Role = 0 THEN 'Admin'
                    WHEN Role = 1 THEN 'Tech'
                    WHEN Role = 2 THEN 'ServiceAdvisor'
                    ELSE NULL
                END
            ");

            // Drop the enum column
            migrationBuilder.DropColumn(
                name: "Role",
                table: "Employees");

            // Rename the temporary column
            migrationBuilder.RenameColumn(
                name: "RoleTemp",
                table: "Employees",
                newName: "Role");
        }
    }
}

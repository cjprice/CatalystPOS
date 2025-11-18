using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CatalystPOS.Migrations
{
    /// <inheritdoc />
    public partial class AddPartsOrderingIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Core",
                table: "RepairOrderItems",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "PurchaseOrderId",
                table: "RepairOrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "RepairOrderItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Reference",
                table: "PurchaseOrders",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "RepairOrderId",
                table: "PurchaseOrders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Shipping",
                table: "PurchaseOrders",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Tax",
                table: "PurchaseOrders",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "VendorId",
                table: "PurchaseOrders",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Core",
                table: "PurchaseOrderItems",
                type: "TEXT",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "RepairOrderItemId",
                table: "PurchaseOrderItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PurchaseOrderTrackings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PurchaseOrderId = table.Column<long>(type: "INTEGER", nullable: false),
                    TrackingNumber = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Carrier = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrderTrackings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseOrderTrackings_PurchaseOrders_PurchaseOrderId",
                        column: x => x.PurchaseOrderId,
                        principalTable: "PurchaseOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Vendors",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    Website = table.Column<string>(type: "TEXT", maxLength: 512, nullable: true),
                    AddressLine1 = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    AddressLine2 = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    City = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    StateProvince = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    PostalCode = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    TaxId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    AccountRepFirstName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    AccountRepLastName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    AccountRepPhone = table.Column<string>(type: "TEXT", maxLength: 32, nullable: true),
                    AccountRepEmail = table.Column<string>(type: "TEXT", maxLength: 320, nullable: true),
                    NexpartNexLinkLogin = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    NexpartNexLinkPassword = table.Column<string>(type: "TEXT", maxLength: 256, nullable: true),
                    MyPlace4PartsSellerId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    MyPlace4PartsBuyerId = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    StoreNo = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vendors", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RepairOrderItems_PurchaseOrderId",
                table: "RepairOrderItems",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_RepairOrderId",
                table: "PurchaseOrders",
                column: "RepairOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_VendorId",
                table: "PurchaseOrders",
                column: "VendorId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderItems_RepairOrderItemId",
                table: "PurchaseOrderItems",
                column: "RepairOrderItemId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderTrackings_PurchaseOrderId",
                table: "PurchaseOrderTrackings",
                column: "PurchaseOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_Vendors_IsActive",
                table: "Vendors",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Vendors_Name",
                table: "Vendors",
                column: "Name");

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseOrderItems_RepairOrderItems_RepairOrderItemId",
                table: "PurchaseOrderItems",
                column: "RepairOrderItemId",
                principalTable: "RepairOrderItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseOrders_RepairOrders_RepairOrderId",
                table: "PurchaseOrders",
                column: "RepairOrderId",
                principalTable: "RepairOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PurchaseOrders_Vendors_VendorId",
                table: "PurchaseOrders",
                column: "VendorId",
                principalTable: "Vendors",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_RepairOrderItems_PurchaseOrders_PurchaseOrderId",
                table: "RepairOrderItems",
                column: "PurchaseOrderId",
                principalTable: "PurchaseOrders",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseOrderItems_RepairOrderItems_RepairOrderItemId",
                table: "PurchaseOrderItems");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseOrders_RepairOrders_RepairOrderId",
                table: "PurchaseOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_PurchaseOrders_Vendors_VendorId",
                table: "PurchaseOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_RepairOrderItems_PurchaseOrders_PurchaseOrderId",
                table: "RepairOrderItems");

            migrationBuilder.DropTable(
                name: "PurchaseOrderTrackings");

            migrationBuilder.DropTable(
                name: "Vendors");

            migrationBuilder.DropIndex(
                name: "IX_RepairOrderItems_PurchaseOrderId",
                table: "RepairOrderItems");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseOrders_RepairOrderId",
                table: "PurchaseOrders");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseOrders_VendorId",
                table: "PurchaseOrders");

            migrationBuilder.DropIndex(
                name: "IX_PurchaseOrderItems_RepairOrderItemId",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "Core",
                table: "RepairOrderItems");

            migrationBuilder.DropColumn(
                name: "PurchaseOrderId",
                table: "RepairOrderItems");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "RepairOrderItems");

            migrationBuilder.DropColumn(
                name: "Reference",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "RepairOrderId",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "Shipping",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "Tax",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "VendorId",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "Core",
                table: "PurchaseOrderItems");

            migrationBuilder.DropColumn(
                name: "RepairOrderItemId",
                table: "PurchaseOrderItems");
        }
    }
}

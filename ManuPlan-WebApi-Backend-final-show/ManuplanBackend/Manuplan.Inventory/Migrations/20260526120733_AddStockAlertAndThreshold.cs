using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.Inventory.Migrations
{
    /// <inheritdoc />
    public partial class AddStockAlertAndThreshold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LotThresholds",
                columns: table => new
                {
                    ThresholdID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProductID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LocationID = table.Column<int>(type: "int", nullable: false),
                    LotBatch = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ThresholdQuantity = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotThresholds", x => x.ThresholdID);
                    table.ForeignKey(
                        name: "FK_LotThresholds_Locations_LocationID",
                        column: x => x.LocationID,
                        principalTable: "Locations",
                        principalColumn: "LocationID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockAlerts",
                columns: table => new
                {
                    AlertID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotBatch = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LocationID = table.Column<int>(type: "int", nullable: false),
                    RequiredQuantity = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    CurrentStock = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    StillNeeded = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    AlertType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    POLineID = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SourceReference = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockAlerts", x => x.AlertID);
                    table.ForeignKey(
                        name: "FK_StockAlerts_Locations_LocationID",
                        column: x => x.LocationID,
                        principalTable: "Locations",
                        principalColumn: "LocationID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LotThresholds_LocationID",
                table: "LotThresholds",
                column: "LocationID");

            migrationBuilder.CreateIndex(
                name: "IX_LotThresholds_ProductID_LocationID_LotBatch",
                table: "LotThresholds",
                columns: new[] { "ProductID", "LocationID", "LotBatch" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockAlerts_CreatedAt",
                table: "StockAlerts",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_StockAlerts_LocationID",
                table: "StockAlerts",
                column: "LocationID");

            migrationBuilder.CreateIndex(
                name: "IX_StockAlerts_ProductID_Status",
                table: "StockAlerts",
                columns: new[] { "ProductID", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LotThresholds");

            migrationBuilder.DropTable(
                name: "StockAlerts");
        }
    }
}

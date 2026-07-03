using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.CSFR.Migrations
{
    /// <inheritdoc />
    public partial class InitialCSFR : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CostCenters",
                columns: table => new
                {
                    CostCenterID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    GLAccount = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostCenters", x => x.CostCenterID);
                });

            migrationBuilder.CreateTable(
                name: "ProductionCosts",
                columns: table => new
                {
                    CostID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    LaborCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    OverheadCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    ScrapCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    TotalCost = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCosts", x => x.CostID);
                });

            migrationBuilder.CreateTable(
                name: "ScrapRecords",
                columns: table => new
                {
                    ScrapID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Qty = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    RecordedByFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CostImpact = table.Column<decimal>(type: "decimal(18,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScrapRecords", x => x.ScrapID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CostCenters_GLAccount",
                table: "CostCenters",
                column: "GLAccount",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CostCenters_Status",
                table: "CostCenters",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCosts_CalculatedAt",
                table: "ProductionCosts",
                column: "CalculatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCosts_WOID",
                table: "ProductionCosts",
                column: "WOID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCosts_WOID_CalculatedAt",
                table: "ProductionCosts",
                columns: new[] { "WOID", "CalculatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ScrapRecords_ProductID",
                table: "ScrapRecords",
                column: "ProductID");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapRecords_RecordedAt",
                table: "ScrapRecords",
                column: "RecordedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapRecords_WOID",
                table: "ScrapRecords",
                column: "WOID");

            migrationBuilder.CreateIndex(
                name: "IX_ScrapRecords_WOID_RecordedAt",
                table: "ScrapRecords",
                columns: new[] { "WOID", "RecordedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CostCenters");

            migrationBuilder.DropTable(
                name: "ProductionCosts");

            migrationBuilder.DropTable(
                name: "ScrapRecords");
        }
    }
}

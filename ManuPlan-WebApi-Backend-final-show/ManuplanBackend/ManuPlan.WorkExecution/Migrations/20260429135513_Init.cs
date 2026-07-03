using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.WorkExecution.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkOrders",
                columns: table => new
                {
                    WOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BOMVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RoutingVersion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    QtyPlanned = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    QtyCompleted = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReleasedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrders", x => x.WOID);
                });

            migrationBuilder.CreateTable(
                name: "Operations",
                columns: table => new
                {
                    OpID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpSeq = table.Column<int>(type: "int", nullable: false),
                    WorkCenterID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedToFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActualTime = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    OutputQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ScrapQty = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Operations", x => x.OpID);
                    table.ForeignKey(
                        name: "FK_Operations_WorkOrders_WOID",
                        column: x => x.WOID,
                        principalTable: "WorkOrders",
                        principalColumn: "WOID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionLogs",
                columns: table => new
                {
                    LogID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DetailsJSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PerformedByFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionLogs", x => x.LogID);
                    table.ForeignKey(
                        name: "FK_ProductionLogs_Operations_OpID",
                        column: x => x.OpID,
                        principalTable: "Operations",
                        principalColumn: "OpID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionLogs_WorkOrders_WOID",
                        column: x => x.WOID,
                        principalTable: "WorkOrders",
                        principalColumn: "WOID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Operations_WOID_OpSeq",
                table: "Operations",
                columns: new[] { "WOID", "OpSeq" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionLogs_OpID",
                table: "ProductionLogs",
                column: "OpID");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionLogs_WOID",
                table: "ProductionLogs",
                column: "WOID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductionLogs");

            migrationBuilder.DropTable(
                name: "Operations");

            migrationBuilder.DropTable(
                name: "WorkOrders");
        }
    }
}

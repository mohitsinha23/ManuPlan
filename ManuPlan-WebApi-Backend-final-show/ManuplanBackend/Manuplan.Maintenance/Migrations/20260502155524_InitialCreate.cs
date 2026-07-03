using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.Maintenance.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaintenancePlans",
                columns: table => new
                {
                    MaintID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkCenterID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FrequencyHours = table.Column<int>(type: "int", nullable: true),
                    FrequencyDays = table.Column<int>(type: "int", nullable: true),
                    TaskListJSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NextDueAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenancePlans", x => x.MaintID);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceWOs",
                columns: table => new
                {
                    MWOID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaintID = table.Column<int>(type: "int", nullable: true),
                    WorkCenterID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DowntimeMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    PerformedByFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceWOs", x => x.MWOID);
                    table.ForeignKey(
                        name: "FK_MaintenanceWOs_MaintenancePlans_MaintID",
                        column: x => x.MaintID,
                        principalTable: "MaintenancePlans",
                        principalColumn: "MaintID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenancePlans_WorkCenterID",
                table: "MaintenancePlans",
                column: "WorkCenterID");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWOs_MaintID",
                table: "MaintenanceWOs",
                column: "MaintID");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWOs_Status",
                table: "MaintenanceWOs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWOs_WorkCenterID",
                table: "MaintenanceWOs",
                column: "WorkCenterID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenanceWOs");

            migrationBuilder.DropTable(
                name: "MaintenancePlans");
        }
    }
}

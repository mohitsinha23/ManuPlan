using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.QualityManagement.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InspectionPlans",
                columns: table => new
                {
                    PlanID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Stage = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SamplingRuleJSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TestsJSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedByFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionPlans", x => x.PlanID);
                });

            migrationBuilder.CreateTable(
                name: "NonConformances",
                columns: table => new
                {
                    NCID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RelatedWOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DetectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DetectedByFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Disposition = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CAPAJSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NonConformances", x => x.NCID);
                });

            migrationBuilder.CreateTable(
                name: "InspectionResults",
                columns: table => new
                {
                    ResultID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlanID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WOID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SampleID = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TestResultsJSON = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    InspectorFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InspectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Verdict = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    EvidenceURI = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InspectionResults", x => x.ResultID);
                    table.ForeignKey(
                        name: "FK_InspectionResults_InspectionPlans_PlanID",
                        column: x => x.PlanID,
                        principalTable: "InspectionPlans",
                        principalColumn: "PlanID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InspectionResults_InspectedAt",
                table: "InspectionResults",
                column: "InspectedAt");

            migrationBuilder.CreateIndex(
                name: "IX_InspectionResults_PlanID",
                table: "InspectionResults",
                column: "PlanID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InspectionResults");

            migrationBuilder.DropTable(
                name: "NonConformances");

            migrationBuilder.DropTable(
                name: "InspectionPlans");
        }
    }
}

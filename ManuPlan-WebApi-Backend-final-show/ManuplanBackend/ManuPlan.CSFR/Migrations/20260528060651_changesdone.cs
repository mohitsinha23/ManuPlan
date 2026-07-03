using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.CSFR.Migrations
{
    /// <inheritdoc />
    public partial class changesdone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SalePrice",
                table: "ProductionCosts",
                type: "decimal(18,4)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitsProduced",
                table: "ProductionCosts",
                type: "decimal(18,4)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SalePrice",
                table: "ProductionCosts");

            migrationBuilder.DropColumn(
                name: "UnitsProduced",
                table: "ProductionCosts");
        }
    }
}

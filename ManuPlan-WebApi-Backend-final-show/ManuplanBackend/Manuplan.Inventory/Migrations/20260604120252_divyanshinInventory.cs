using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManuPlan.Inventory.Migrations
{
    /// <inheritdoc />
    public partial class divyanshinInventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsResolved",
                table: "CycleCounts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionReason",
                table: "CycleCounts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ResolvedAt",
                table: "CycleCounts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResolvedByFK",
                table: "CycleCounts",
                type: "uniqueidentifier",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsResolved",
                table: "CycleCounts");

            migrationBuilder.DropColumn(
                name: "ResolutionReason",
                table: "CycleCounts");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "CycleCounts");

            migrationBuilder.DropColumn(
                name: "ResolvedByFK",
                table: "CycleCounts");
        }
    }
}

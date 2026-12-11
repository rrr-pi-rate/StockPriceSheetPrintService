using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockPriceSheetPrintService.Migrations
{
    /// <inheritdoc />
    public partial class AddJuneLastNav : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "LastNav",
                table: "JuneShares",
                type: "numeric",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastNavDate",
                table: "JuneShares",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastNav",
                table: "JuneShares");

            migrationBuilder.DropColumn(
                name: "LastNavDate",
                table: "JuneShares");
        }
    }
}

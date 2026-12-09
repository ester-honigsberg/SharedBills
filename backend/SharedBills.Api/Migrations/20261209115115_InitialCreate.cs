using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBills.Api.Migrations;

/// <inheritdoc />
public partial class _20261209115115_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EmailOutbox",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ToEmail = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                Subject = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                HtmlBody = table.Column<string>(type: "TEXT", nullable: false),
                DedupeKey = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                Status = table.Column<int>(type: "INTEGER", nullable: false),
                Attempts = table.Column<int>(type: "INTEGER", nullable: false),
                LastError = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                SentAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmailOutbox", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Partners",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                IsPrimary = table.Column<bool>(type: "INTEGER", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Partners", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "UtilityTariffSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                VatRate = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityPricePerKwh = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityFixedDistributionPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityFixedSupplyPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityKvaPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityKvaQuantity = table.Column<decimal>(type: "TEXT", nullable: false),
                WaterPricePerCubicMeter = table.Column<decimal>(type: "TEXT", nullable: false),
                WaterSharedDifferenceFor60Days = table.Column<decimal>(type: "TEXT", nullable: false),
                WaterDifferenceReferenceDays = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UtilityTariffSettings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PartnerMeterReadings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                PartnerId = table.Column<int>(type: "INTEGER", nullable: false),
                MeterType = table.Column<int>(type: "INTEGER", nullable: false),
                PreviousReadingDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                CurrentReadingDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                PreviousReading = table.Column<decimal>(type: "TEXT", nullable: false),
                CurrentReading = table.Column<decimal>(type: "TEXT", nullable: false),
                IsMeterReplacement = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PartnerMeterReadings", x => x.Id);
                table.ForeignKey(
                    name: "FK_PartnerMeterReadings_Partners_PartnerId",
                    column: x => x.PartnerId,
                    principalTable: "Partners",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PartnerUtilityCalculations",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                PartnerId = table.Column<int>(type: "INTEGER", nullable: false),
                MeterType = table.Column<int>(type: "INTEGER", nullable: false),
                PreviousReadingDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                CurrentReadingDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                PreviousReading = table.Column<decimal>(type: "TEXT", nullable: false),
                CurrentReading = table.Column<decimal>(type: "TEXT", nullable: false),
                Days = table.Column<int>(type: "INTEGER", nullable: false),
                SharedWaterDifference = table.Column<decimal>(type: "TEXT", nullable: false),
                VatRate = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityPricePerKwh = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityFixedDistributionPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityFixedSupplyPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityKvaPrice = table.Column<decimal>(type: "TEXT", nullable: false),
                ElectricityKvaQuantity = table.Column<decimal>(type: "TEXT", nullable: false),
                WaterPricePerCubicMeter = table.Column<decimal>(type: "TEXT", nullable: false),
                PartnerCountForAllocation = table.Column<int>(type: "INTEGER", nullable: false),
                ConsumptionAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                FixedAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                KvaAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                SubtotalBeforeVat = table.Column<decimal>(type: "TEXT", nullable: false),
                VatAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                TotalAmount = table.Column<decimal>(type: "TEXT", nullable: false),
                CalculatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PartnerUtilityCalculations", x => x.Id);
                table.ForeignKey(
                    name: "FK_PartnerUtilityCalculations_Partners_PartnerId",
                    column: x => x.PartnerId,
                    principalTable: "Partners",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmailOutbox_Status",
            table: "EmailOutbox",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_PartnerMeterReadings_PartnerId",
            table: "PartnerMeterReadings",
            column: "PartnerId");

        migrationBuilder.CreateIndex(
            name: "IX_Partners_Name",
            table: "Partners",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_PartnerUtilityCalculations_PartnerId",
            table: "PartnerUtilityCalculations",
            column: "PartnerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmailOutbox");

        migrationBuilder.DropTable(
            name: "PartnerMeterReadings");

        migrationBuilder.DropTable(
            name: "PartnerUtilityCalculations");

        migrationBuilder.DropTable(
            name: "UtilityTariffSettings");

        migrationBuilder.DropTable(
            name: "Partners");
    }
}

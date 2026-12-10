using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SharedBills.Api.Migrations;

/// <inheritdoc />
public partial class _20261210095417_AddPartnerBankDetailsAndAuth : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BankDetails",
            table: "Partners",
            type: "TEXT",
            maxLength: 500,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "AuthSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                UpdatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuthSettings", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuthSettings");

        migrationBuilder.DropColumn(
            name: "BankDetails",
            table: "Partners");
    }
}

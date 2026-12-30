using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Dienstsaldo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "Austrittsdatum",
                table: "Person",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "Eintrittsdatum",
                table: "Person",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MonatsSaldo",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Jahr = table.Column<int>(type: "INTEGER", nullable: false),
                    Monat = table.Column<int>(type: "INTEGER", nullable: false),
                    PensumProzent = table.Column<int>(type: "INTEGER", nullable: false),
                    TageImMonat = table.Column<int>(type: "INTEGER", nullable: false),
                    VerfuegbareTage = table.Column<int>(type: "INTEGER", nullable: false),
                    Gewicht = table.Column<decimal>(type: "TEXT", precision: 28, scale: 10, nullable: false),
                    SummeGewichte = table.Column<decimal>(type: "TEXT", precision: 28, scale: 10, nullable: false),
                    DiensteGesamt = table.Column<int>(type: "INTEGER", nullable: false),
                    Soll = table.Column<decimal>(type: "TEXT", precision: 28, scale: 10, nullable: false),
                    Dienste = table.Column<int>(type: "INTEGER", nullable: false),
                    FestgeschriebenAm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MonatsSaldo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MonatsSaldo_Person_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MonatsSaldo_Jahr_Monat",
                table: "MonatsSaldo",
                columns: new[] { "Jahr", "Monat" });

            migrationBuilder.CreateIndex(
                name: "IX_MonatsSaldo_PersonId_Jahr_Monat",
                table: "MonatsSaldo",
                columns: new[] { "PersonId", "Jahr", "Monat" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MonatsSaldo");

            migrationBuilder.DropColumn(
                name: "Austrittsdatum",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "Eintrittsdatum",
                table: "Person");
        }
    }
}

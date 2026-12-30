using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ErfahrungAufbewahrung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // §31.2: Erfahrung als Häkchen je Fachbereich; vorhandene Dienstjahre ≥ 2 gelten als erfahren.
            migrationBuilder.AddColumn<bool>(
                name: "ErfahrenGyn",
                table: "Person",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ErfahrenGeburtshilfe",
                table: "Person",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE \"Person\" SET \"ErfahrenGyn\" = CASE WHEN \"DienstjahreGyn\" >= 2 THEN 1 ELSE 0 END, \"ErfahrenGeburtshilfe\" = CASE WHEN \"DienstjahreGeburtshilfe\" >= 2 THEN 1 ELSE 0 END;");

            migrationBuilder.DropColumn(
                name: "DienstjahreGyn",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "DienstjahreGeburtshilfe",
                table: "Person");

            migrationBuilder.AddColumn<string>(
                name: "Bemerkung",
                table: "Person",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DeaktiviertAm",
                table: "Person",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Person",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            // §31.3: Bereits deaktivierte Personen erhalten das Migrationsdatum als Deaktivierungsdatum (Beginn der Löschfrist).
            migrationBuilder.Sql("UPDATE \"Person\" SET \"DeaktiviertAm\" = date('now', 'localtime') WHERE \"Aktiv\" = 0;");

            migrationBuilder.CreateTable(
                name: "SaldoUebertrag",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    BisSchluessel = table.Column<int>(type: "INTEGER", nullable: false),
                    Soll = table.Column<decimal>(type: "TEXT", precision: 28, scale: 10, nullable: false),
                    Dienste = table.Column<int>(type: "INTEGER", nullable: false),
                    FestgeschriebenAm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaldoUebertrag", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaldoUebertrag_Person_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SaldoUebertrag_PersonId",
                table: "SaldoUebertrag",
                column: "PersonId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SaldoUebertrag");

            migrationBuilder.DropColumn(
                name: "Bemerkung",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "DeaktiviertAm",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Person");

            migrationBuilder.AddColumn<int>(
                name: "DienstjahreGyn",
                table: "Person",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DienstjahreGeburtshilfe",
                table: "Person",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("UPDATE \"Person\" SET \"DienstjahreGyn\" = CASE WHEN \"ErfahrenGyn\" = 1 THEN 2 ELSE 0 END, \"DienstjahreGeburtshilfe\" = CASE WHEN \"ErfahrenGeburtshilfe\" = 1 THEN 2 ELSE 0 END;");

            migrationBuilder.DropColumn(
                name: "ErfahrenGyn",
                table: "Person");

            migrationBuilder.DropColumn(
                name: "ErfahrenGeburtshilfe",
                table: "Person");
        }
    }
}

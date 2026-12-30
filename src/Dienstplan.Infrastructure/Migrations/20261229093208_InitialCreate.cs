using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Holiday",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Bezeichnung = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Aktiv = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Holiday", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Person",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Kuerzel = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, collation: "NOCASE"),
                    PensumProzent = table.Column<int>(type: "INTEGER", nullable: false),
                    KannGyn = table.Column<bool>(type: "INTEGER", nullable: false),
                    KannGeburtshilfe = table.Column<bool>(type: "INTEGER", nullable: false),
                    DienstjahreGyn = table.Column<int>(type: "INTEGER", nullable: false),
                    DienstjahreGeburtshilfe = table.Column<int>(type: "INTEGER", nullable: false),
                    Aktiv = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Person", x => x.Id);
                    table.CheckConstraint("CK_Person_Qualifikation", "KannGyn = 1 OR KannGeburtshilfe = 1");
                });

            migrationBuilder.CreateTable(
                name: "PlanVersion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Jahr = table.Column<int>(type: "INTEGER", nullable: false),
                    Monat = table.Column<int>(type: "INTEGER", nullable: false),
                    Seed = table.Column<int>(type: "INTEGER", nullable: false),
                    ErstelltAm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanVersion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Absence",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Von = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Bis = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Typ = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Bemerkung = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Absence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Absence_Person_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Duty",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Diensttyp = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PlanVersionId = table.Column<int>(type: "INTEGER", nullable: false),
                    ManuellGeaendert = table.Column<bool>(type: "INTEGER", nullable: false),
                    OffenGrund = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Duty", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Duty_Person_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Duty_PlanVersion_PlanVersionId",
                        column: x => x.PlanVersionId,
                        principalTable: "PlanVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChangeLog",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Datum = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DutyId = table.Column<int>(type: "INTEGER", nullable: true),
                    AltePersonId = table.Column<int>(type: "INTEGER", nullable: true),
                    NeuePersonId = table.Column<int>(type: "INTEGER", nullable: true),
                    Aktion = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    Begruendung = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    Regelwarnungen = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    BestaetigteAusnahmen = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChangeLog", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChangeLog_Duty_DutyId",
                        column: x => x.DutyId,
                        principalTable: "Duty",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Absence_PersonId_Von_Bis",
                table: "Absence",
                columns: new[] { "PersonId", "Von", "Bis" });

            migrationBuilder.CreateIndex(
                name: "IX_Absence_Von_Bis",
                table: "Absence",
                columns: new[] { "Von", "Bis" });

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLog_Datum",
                table: "ChangeLog",
                column: "Datum");

            migrationBuilder.CreateIndex(
                name: "IX_ChangeLog_DutyId",
                table: "ChangeLog",
                column: "DutyId");

            migrationBuilder.CreateIndex(
                name: "IX_Duty_Datum",
                table: "Duty",
                column: "Datum");

            migrationBuilder.CreateIndex(
                name: "IX_Duty_PersonId",
                table: "Duty",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Duty_PlanVersionId_Datum_Diensttyp",
                table: "Duty",
                columns: new[] { "PlanVersionId", "Datum", "Diensttyp" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Holiday_Datum",
                table: "Holiday",
                column: "Datum",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Person_Aktiv",
                table: "Person",
                column: "Aktiv");

            migrationBuilder.CreateIndex(
                name: "IX_Person_Kuerzel",
                table: "Person",
                column: "Kuerzel",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlanVersion_Jahr_Monat_Status",
                table: "PlanVersion",
                columns: new[] { "Jahr", "Monat", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Absence");

            migrationBuilder.DropTable(
                name: "ChangeLog");

            migrationBuilder.DropTable(
                name: "Holiday");

            migrationBuilder.DropTable(
                name: "Duty");

            migrationBuilder.DropTable(
                name: "Person");

            migrationBuilder.DropTable(
                name: "PlanVersion");
        }
    }
}

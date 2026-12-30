using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Feiertagsverteilung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeiertagsZuteilung",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Jahr = table.Column<int>(type: "INTEGER", nullable: false),
                    Datum = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Diensttyp = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                    Seed = table.Column<int>(type: "INTEGER", nullable: false),
                    ErstelltAm = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeiertagsZuteilung", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeiertagsZuteilung_Person_PersonId",
                        column: x => x.PersonId,
                        principalTable: "Person",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeiertagsZuteilung_Datum_Diensttyp",
                table: "FeiertagsZuteilung",
                columns: new[] { "Datum", "Diensttyp" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeiertagsZuteilung_Jahr",
                table: "FeiertagsZuteilung",
                column: "Jahr");

            migrationBuilder.CreateIndex(
                name: "IX_FeiertagsZuteilung_PersonId",
                table: "FeiertagsZuteilung",
                column: "PersonId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeiertagsZuteilung");
        }
    }
}

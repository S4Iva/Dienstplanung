using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Benutzer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Benutzer",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Benutzername = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    PasswortHash = table.Column<string>(type: "TEXT", maxLength: 512, nullable: false),
                    PasswortSalt = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Rolle = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Aktiv = table.Column<bool>(type: "INTEGER", nullable: false),
                    ErstelltAm = table.Column<DateTime>(type: "TEXT", nullable: false),
                    GeaendertAm = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Benutzer", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Benutzer_Benutzername",
                table: "Benutzer",
                column: "Benutzername",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Benutzer");
        }
    }
}

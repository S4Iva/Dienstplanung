using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BenutzerInProtokoll : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Benutzername",
                table: "ChangeLog",
                type: "TEXT",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Benutzername",
                table: "ChangeLog");
        }
    }
}

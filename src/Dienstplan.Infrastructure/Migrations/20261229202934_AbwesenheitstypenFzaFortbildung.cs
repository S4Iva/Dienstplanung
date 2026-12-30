using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AbwesenheitstypenFzaFortbildung : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sabbatical entfällt als Abwesenheitsart (29.12.2026): bestehende Einträge bleiben als Urlaub erhalten.
            migrationBuilder.Sql("UPDATE \"Absence\" SET \"Typ\" = 'Urlaub', \"Bemerkung\" = TRIM(COALESCE(\"Bemerkung\", '') || ' (ehemals Sabbatical)') WHERE \"Typ\" = 'Sabbatical';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

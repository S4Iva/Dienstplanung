using Dienstplan.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dienstplan.Infrastructure.Migrations
{
    [DbContext(typeof(DienstplanDbContext))]
    [Migration("20261230170000_Wochentagsverfuegbarkeit")]
    public partial class Wochentagsverfuegbarkeit : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>("KannMontags", "Person", "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>("KannDienstags", "Person", "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>("KannMittwochs", "Person", "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>("KannDonnerstags", "Person", "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>("KannFreitags", "Person", "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>("KannSamstags", "Person", "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<bool>("KannSonntags", "Person", "INTEGER", nullable: false, defaultValue: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn("KannMontags", "Person");
            migrationBuilder.DropColumn("KannDienstags", "Person");
            migrationBuilder.DropColumn("KannMittwochs", "Person");
            migrationBuilder.DropColumn("KannDonnerstags", "Person");
            migrationBuilder.DropColumn("KannFreitags", "Person");
            migrationBuilder.DropColumn("KannSamstags", "Person");
            migrationBuilder.DropColumn("KannSonntags", "Person");
        }
    }
}

using Dienstplan.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dienstplan.Infrastructure.Persistence;

public class DienstplanDbContext(DbContextOptions<DienstplanDbContext> options) : DbContext(options)
{
    public DbSet<Person> Personen => Set<Person>();
    public DbSet<Absence> Abwesenheiten => Set<Absence>();
    public DbSet<Holiday> Feiertage => Set<Holiday>();
    public DbSet<PlanVersion> PlanVersionen => Set<PlanVersion>();
    public DbSet<Duty> Dienste => Set<Duty>();
    public DbSet<ChangeLog> Protokoll => Set<ChangeLog>();
    public DbSet<MonatsSaldo> MonatsSalden => Set<MonatsSaldo>();
    public DbSet<FeiertagsZuteilung> FeiertagsZuteilungen => Set<FeiertagsZuteilung>();
    public DbSet<SaldoUebertrag> SaldoUebertraege => Set<SaldoUebertrag>();
    public DbSet<Benutzer> Benutzer => Set<Benutzer>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Benutzer>(e =>
        {
            e.ToTable("Benutzer");
            e.Property(b => b.Benutzername).HasMaxLength(50).IsRequired();
            e.Property(b => b.PasswortHash).HasMaxLength(512).IsRequired();
            e.Property(b => b.PasswortSalt).HasMaxLength(256).IsRequired();
            e.Property(b => b.Rolle).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(b => b.Benutzername).IsUnique();
        });

        b.Entity<Person>(e =>
        {
            e.ToTable("Person");
            e.Property(p => p.Kuerzel).HasMaxLength(20).IsRequired().UseCollation("NOCASE");
            e.HasIndex(p => p.Kuerzel).IsUnique();
            e.Property(p => p.Name).HasMaxLength(Person.MaxLaengeName);
            e.Property(p => p.Bemerkung).HasMaxLength(Person.MaxLaengeBemerkung);
            e.Property(p => p.KannMontags).HasDefaultValue(true);
            e.Property(p => p.KannDienstags).HasDefaultValue(true);
            e.Property(p => p.KannMittwochs).HasDefaultValue(true);
            e.Property(p => p.KannDonnerstags).HasDefaultValue(true);
            e.Property(p => p.KannFreitags).HasDefaultValue(true);
            e.Property(p => p.KannSamstags).HasDefaultValue(true);
            e.Property(p => p.KannSonntags).HasDefaultValue(true);
            e.HasIndex(p => p.Aktiv);
            e.ToTable(t => t.HasCheckConstraint("CK_Person_Qualifikation", "KannGyn = 1 OR KannGeburtshilfe = 1"));
            e.Ignore(p => p.Monatsmaximum);
            e.Ignore(p => p.IstAnonymisiert);
            e.Ignore(p => p.LoeschbarAb);
        });

        b.Entity<Absence>(e =>
        {
            e.ToTable("Absence");
            e.Property(a => a.Typ).HasConversion<string>().HasMaxLength(20);
            e.Property(a => a.Bemerkung).HasMaxLength(200);
            e.HasOne(a => a.Person).WithMany().HasForeignKey(a => a.PersonId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => new { a.PersonId, a.Von, a.Bis });
            e.HasIndex(a => new { a.Von, a.Bis });
            e.Ignore(a => a.IstSperrend);
        });

        b.Entity<FeiertagsZuteilung>(e =>
        {
            e.ToTable("FeiertagsZuteilung");
            e.Property(z => z.Diensttyp).HasConversion<string>().HasMaxLength(20);
            e.HasOne(z => z.Person).WithMany().HasForeignKey(z => z.PersonId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(z => new { z.Datum, z.Diensttyp }).IsUnique();
            e.HasIndex(z => z.Jahr);
        });

        b.Entity<MonatsSaldo>(e =>
        {
            e.ToTable("MonatsSaldo");
            e.HasOne(s => s.Person).WithMany().HasForeignKey(s => s.PersonId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.PersonId, s.Jahr, s.Monat }).IsUnique();
            e.HasIndex(s => new { s.Jahr, s.Monat });
            e.Property(s => s.Soll).HasPrecision(28, 10);
            e.Property(s => s.Gewicht).HasPrecision(28, 10);
            e.Property(s => s.SummeGewichte).HasPrecision(28, 10);
            e.Ignore(s => s.Saldo);
        });

        b.Entity<SaldoUebertrag>(e =>
        {
            e.ToTable("SaldoUebertrag");
            e.HasOne(s => s.Person).WithMany().HasForeignKey(s => s.PersonId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => s.PersonId).IsUnique();
            e.Property(s => s.Soll).HasPrecision(28, 10);
        });

        b.Entity<Holiday>(e =>
        {
            e.ToTable("Holiday");
            e.Property(h => h.Bezeichnung).HasMaxLength(100).IsRequired();
            e.HasIndex(h => h.Datum).IsUnique();
        });

        b.Entity<PlanVersion>(e =>
        {
            e.ToTable("PlanVersion");
            e.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(p => new { p.Jahr, p.Monat, p.Status });
            e.HasMany(p => p.Duties).WithOne(d => d.PlanVersion).HasForeignKey(d => d.PlanVersionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Duty>(e =>
        {
            e.ToTable("Duty");
            e.Property(d => d.Diensttyp).HasConversion<string>().HasMaxLength(20);
            e.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(d => d.OffenGrund).HasMaxLength(500);
            e.HasOne(d => d.Person).WithMany().HasForeignKey(d => d.PersonId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(d => new { d.PlanVersionId, d.Datum, d.Diensttyp }).IsUnique();
            e.HasIndex(d => d.Datum);
            e.HasIndex(d => d.PersonId);
        });

        b.Entity<ChangeLog>(e =>
        {
            e.ToTable("ChangeLog");
            e.Property(c => c.Aktion).HasConversion<string>().HasMaxLength(30);
            e.Property(c => c.Begruendung).HasMaxLength(1000);
            e.Property(c => c.Regelwarnungen).HasMaxLength(4000);
            e.Property(c => c.BestaetigteAusnahmen).HasMaxLength(1000);
            e.Property(c => c.Benutzername).HasMaxLength(50);
            e.HasOne(c => c.Duty).WithMany().HasForeignKey(c => c.DutyId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(c => c.Datum);
        });
    }
}

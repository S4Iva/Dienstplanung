using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dienstplan.Infrastructure.Repositories;

public sealed class PersonRepository(IDbContextFactory<DienstplanDbContext> f) : IPersonRepository
{
    public async Task<List<Person>> GetAllAsync(bool nurAktive = false, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var q = db.Personen.AsNoTracking();
        if (nurAktive) q = q.Where(p => p.Aktiv);
        return await q.OrderBy(p => p.Kuerzel).ToListAsync(ct);
    }

    public async Task<Person?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Personen.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<bool> KuerzelExistiertAsync(string kuerzel, int? ausserId = null, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Personen.AnyAsync(p => p.Kuerzel == kuerzel && p.Id != ausserId, ct);
    }

    public async Task<bool> HatDiensteAsync(int personId, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Dienste.AnyAsync(d => d.PersonId == personId, ct);
    }

    public async Task<Person> AddAsync(Person person, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Personen.Add(person);
        await db.SaveChangesAsync(ct);
        return person;
    }

    public async Task UpdateAsync(Person person, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Personen.Update(person);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Personen.Where(p => p.Id == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class AbsenceRepository(IDbContextFactory<DienstplanDbContext> f) : IAbsenceRepository
{
    public async Task<List<Absence>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Abwesenheiten.AsNoTracking().OrderBy(a => a.Von).ToListAsync(ct);
    }

    public async Task<List<Absence>> GetImZeitraumAsync(DateOnly von, DateOnly bis, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Abwesenheiten.AsNoTracking().Where(a => a.Von <= bis && a.Bis >= von).ToListAsync(ct);
    }

    public async Task<Absence> AddAsync(Absence absence, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Abwesenheiten.Add(absence);
        await db.SaveChangesAsync(ct);
        return absence;
    }

    public async Task UpdateAsync(Absence absence, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Abwesenheiten.Update(absence);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Abwesenheiten.Where(a => a.Id == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class HolidayRepository(IDbContextFactory<DienstplanDbContext> f) : IHolidayRepository
{
    public async Task<List<Holiday>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Feiertage.AsNoTracking().OrderBy(h => h.Datum).ToListAsync(ct);
    }

    public async Task<List<Holiday>> GetImZeitraumAsync(DateOnly von, DateOnly bis, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Feiertage.AsNoTracking().Where(h => h.Datum >= von && h.Datum <= bis).ToListAsync(ct);
    }

    public async Task<bool> DatumExistiertAsync(DateOnly datum, int? ausserId = null, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Feiertage.AnyAsync(h => h.Datum == datum && h.Id != ausserId, ct);
    }

    public async Task<Holiday> AddAsync(Holiday holiday, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Feiertage.Add(holiday);
        await db.SaveChangesAsync(ct);
        return holiday;
    }

    public async Task UpdateAsync(Holiday holiday, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Feiertage.Update(holiday);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Feiertage.Where(h => h.Id == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class PlanRepository(IDbContextFactory<DienstplanDbContext> f) : IPlanRepository
{
    public async Task<PlanVersion?> GetAktuellePlanVersionAsync(int jahr, int monat, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.PlanVersionen.AsNoTracking()
            .Include(p => p.Duties.OrderBy(d => d.Datum).ThenBy(d => d.Diensttyp))
            .Where(p => p.Jahr == jahr && p.Monat == monat && p.Status != PlanStatus.Archiviert)
            .OrderByDescending(p => p.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<List<Duty>> GetDutiesAsync(DateOnly von, DateOnly bis, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Dienste.AsNoTracking()
            .Where(d => d.Datum >= von && d.Datum <= bis && d.PlanVersion!.Status != PlanStatus.Archiviert)
            .OrderBy(d => d.Datum).ThenBy(d => d.Diensttyp)
            .ToListAsync(ct);
    }

    public async Task<Duty?> GetDutyAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Dienste.AsNoTracking().Include(d => d.PlanVersion).FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<PlanVersion> SpeichereNeuePlanVersionAsync(PlanVersion neu, ChangeLog protokoll, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        await db.PlanVersionen
            .Where(p => p.Jahr == neu.Jahr && p.Monat == neu.Monat && p.Status != PlanStatus.Archiviert)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PlanStatus.Archiviert), ct);

        db.PlanVersionen.Add(neu);
        db.Protokoll.Add(protokoll);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return neu;
    }

    public async Task SpeichereAenderungenAsync(IEnumerable<Duty> dienste, IEnumerable<ChangeLog> protokoll, IEnumerable<Absence>? neueAbwesenheiten = null, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        foreach (var d in dienste)
        {
            var gespeichert = await db.Dienste.FirstAsync(x => x.Id == d.Id, ct);
            gespeichert.PersonId = d.PersonId;
            gespeichert.Status = d.Status;
            gespeichert.ManuellGeaendert = d.ManuellGeaendert;
            gespeichert.OffenGrund = d.OffenGrund;
        }

        db.Protokoll.AddRange(protokoll);
        if (neueAbwesenheiten is not null)
            db.Abwesenheiten.AddRange(neueAbwesenheiten);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<List<PlanVersion>> GetPlanMonateAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.PlanVersionen.AsNoTracking().Where(p => p.Status != PlanStatus.Archiviert)
            .OrderBy(p => p.Jahr).ThenBy(p => p.Monat).ToListAsync(ct);
    }

    public async Task SetzeStatusAsync(int planVersionId, PlanStatus status, ChangeLog protokoll, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var plan = await db.PlanVersionen.FirstAsync(p => p.Id == planVersionId, ct);
        plan.Status = status;
        db.Protokoll.Add(protokoll);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}

public sealed class FeiertagsZuteilungRepository(IDbContextFactory<DienstplanDbContext> f) : IFeiertagsZuteilungRepository
{
    public async Task<List<FeiertagsZuteilung>> GetImZeitraumAsync(DateOnly von, DateOnly bis, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.FeiertagsZuteilungen.AsNoTracking().Where(z => z.Datum >= von && z.Datum <= bis)
            .OrderBy(z => z.Datum).ThenBy(z => z.Diensttyp).ToListAsync(ct);
    }

    public async Task SetzeAsync(DateOnly datum, Diensttyp typ, int? personId, DateTime zeitpunkt, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.FeiertagsZuteilungen.Where(z => z.Datum == datum && z.Diensttyp == typ).ExecuteDeleteAsync(ct);
        if (personId is { } pid)
            db.FeiertagsZuteilungen.Add(new FeiertagsZuteilung { Jahr = datum.Year, Datum = datum, Diensttyp = typ, PersonId = pid, ErstelltAm = zeitpunkt });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task ErsetzeAsync(IReadOnlyCollection<DateOnly> tage, IEnumerable<FeiertagsZuteilung> neu, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.FeiertagsZuteilungen.Where(z => tage.Contains(z.Datum)).ExecuteDeleteAsync(ct);
        db.FeiertagsZuteilungen.AddRange(neu);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}

public sealed class SaldoRepository(IDbContextFactory<DienstplanDbContext> f) : ISaldoRepository
{
    public async Task<List<MonatsSaldo>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.MonatsSalden.AsNoTracking().ToListAsync(ct);
    }

    public async Task ErsetzeMonatAsync(int jahr, int monat, IEnumerable<MonatsSaldo> werte, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.MonatsSalden.Where(s => s.Jahr == jahr && s.Monat == monat).ExecuteDeleteAsync(ct);
        db.MonatsSalden.AddRange(werte);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<List<SaldoUebertrag>> GetUebertraegeAsync(CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.SaldoUebertraege.AsNoTracking().ToListAsync(ct);
    }
}

/// <summary>§31.3 Aufbewahrung und Löschung.</summary>
public sealed class AufbewahrungRepository(IDbContextFactory<DienstplanDbContext> f) : IAufbewahrungRepository
{
    public async Task<bool> HatPlandatenVorAsync(DateOnly stichtag, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var schluessel = stichtag.Year * 12 + stichtag.Month;
        var zeitpunkt = stichtag.ToDateTime(TimeOnly.MinValue);
        return await db.PlanVersionen.AnyAsync(p => p.Jahr * 12 + p.Monat < schluessel, ct)
            || await db.Dienste.AnyAsync(d => d.Datum < stichtag, ct)
            || await db.Abwesenheiten.AnyAsync(a => a.Bis < stichtag, ct)
            || await db.Protokoll.AnyAsync(c => c.Datum < zeitpunkt, ct)
            || await db.FeiertagsZuteilungen.AnyAsync(z => z.Datum < stichtag, ct)
            || await db.MonatsSalden.AnyAsync(s => s.Jahr * 12 + s.Monat < schluessel, ct);
    }

    public async Task<PlandatenLoeschung> LoeschePlandatenAsync(DateOnly stichtag, IReadOnlyCollection<SaldoUebertrag> uebertraege, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var schluessel = stichtag.Year * 12 + stichtag.Month;
        var zeitpunkt = stichtag.ToDateTime(TimeOnly.MinValue);

        await db.SaldoUebertraege.ExecuteDeleteAsync(ct);
        db.SaldoUebertraege.AddRange(uebertraege);
        await db.SaveChangesAsync(ct);

        var alteVersionen = db.PlanVersionen.Where(p => p.Jahr * 12 + p.Monat < schluessel).Select(p => p.Id);
        var protokoll = await db.Protokoll.Where(c => c.Datum < zeitpunkt).ExecuteDeleteAsync(ct);
        var dienste = await db.Dienste.Where(d => alteVersionen.Contains(d.PlanVersionId) || d.Datum < stichtag).ExecuteDeleteAsync(ct);
        var versionen = await db.PlanVersionen.Where(p => p.Jahr * 12 + p.Monat < schluessel).ExecuteDeleteAsync(ct);
        var abwesenheiten = await db.Abwesenheiten.Where(a => a.Bis < stichtag).ExecuteDeleteAsync(ct);
        var zuteilungen = await db.FeiertagsZuteilungen.Where(z => z.Datum < stichtag).ExecuteDeleteAsync(ct);
        var salden = await db.MonatsSalden.Where(s => s.Jahr * 12 + s.Monat < schluessel).ExecuteDeleteAsync(ct);

        await tx.CommitAsync(ct);
        return new PlandatenLoeschung(versionen, dienste, abwesenheiten, protokoll, zuteilungen, salden);
    }

    public async Task AnonymisiereAsync(int personId, string kuerzel, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Personen.Where(p => p.Id == personId).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.Kuerzel, kuerzel)
            .SetProperty(p => p.Name, (string?)null)
            .SetProperty(p => p.Bemerkung, (string?)null), ct);
        await db.Abwesenheiten.Where(a => a.PersonId == personId).ExecuteDeleteAsync(ct);
        await db.FeiertagsZuteilungen.Where(z => z.PersonId == personId).ExecuteDeleteAsync(ct);
        await db.MonatsSalden.Where(s => s.PersonId == personId).ExecuteDeleteAsync(ct);
        await db.SaldoUebertraege.Where(s => s.PersonId == personId).ExecuteDeleteAsync(ct);
        await tx.CommitAsync(ct);
    }
}

public sealed class BenutzerRepository(IDbContextFactory<DienstplanDbContext> f) : IBenutzerRepository
{
    public async Task<List<Benutzer>> GetAllAsync(bool nurAktive = true, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var q = db.Benutzer.AsNoTracking();
        if (nurAktive)
            q = q.Where(b => b.Aktiv);
        return await q.OrderBy(b => b.Benutzername).ToListAsync(ct);
    }

    public async Task<Benutzer?> GetByNameAsync(string benutzername, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Benutzer.FirstOrDefaultAsync(b => b.Benutzername == benutzername, ct);
    }

    public async Task<Benutzer?> GetAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Benutzer.FirstOrDefaultAsync(b => b.Id == id, ct);
    }

    public async Task<bool> NameExistiertAsync(string benutzername, int? ausserId = null, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        return await db.Benutzer.AnyAsync(b => b.Benutzername == benutzername && b.Id != ausserId, ct);
    }

    public async Task<Benutzer> AddAsync(Benutzer benutzer, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Benutzer.Add(benutzer);
        await db.SaveChangesAsync(ct);
        return benutzer;
    }

    public async Task UpdateAsync(Benutzer benutzer, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        db.Benutzer.Update(benutzer);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        await db.Benutzer.Where(b => b.Id == id).ExecuteDeleteAsync(ct);
    }
}

public sealed class ChangeLogRepository(IDbContextFactory<DienstplanDbContext> f) : IChangeLogRepository
{
    public async Task<List<ChangeLog>> GetAllAsync(DateTime? von = null, DateTime? bis = null, CancellationToken ct = default)
    {
        await using var db = await f.CreateDbContextAsync(ct);
        var q = db.Protokoll.AsNoTracking().Include(c => c.Duty).AsQueryable();
        if (von is { } v) q = q.Where(c => c.Datum >= v);
        if (bis is { } b) q = q.Where(c => c.Datum <= b);
        return await q.OrderByDescending(c => c.Datum).ToListAsync(ct);
    }
}

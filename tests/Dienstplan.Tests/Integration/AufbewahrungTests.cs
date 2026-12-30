using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Infrastructure;
using Dienstplan.Infrastructure.Persistence;
using Dienstplan.Application;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Integration;

/// <summary>§31.3 Aufbewahrung und Löschung, UI-036 Sicherung beim Start.</summary>
public class AufbewahrungTests : IAsyncLifetime
{
    private readonly TestUmgebung _u = new();
    public Task InitializeAsync() => _u.InitializeAsync();
    public Task DisposeAsync() => _u.DisposeAsync();

    private AufbewahrungService Aufbewahrung => _u.Get<AufbewahrungService>();
    private SaldoService Saldo => _u.Get<SaldoService>();

    /// <summary>Plant und gibt Dezember 2026 bis Februar 2027 frei; März 2027 bleibt Entwurf (live berechnet).</summary>
    private async Task<List<Person>> PlaeneAsync()
    {
        var team = await _u.LegeTeamAnAsync(12, i => P(0, pensum: i % 3 == 0 ? 50 : 100));
        await _u.Get<AbwesenheitService>().SpeichernAsync(new Absence { PersonId = team[0].Id, Von = D(2026, 12, 1), Bis = D(2026, 12, 10), Typ = AbwesenheitsTyp.Urlaub });
        foreach (var (j, m) in new[] { (2026, 12), (2027, 1), (2027, 2), (2027, 3) })
        {
            Assert.True((await _u.Dienstplan.GeneriereAsync(j, m, seed: m)).Durchgefuehrt);
            if (m != 3) Assert.True((await _u.Dienstplan.FreigebenAsync(j, m)).Erfolg);
        }
        return team;
    }

    [Fact]
    public async Task P31_PlandatenAelterAlsZweiKalenderjahreWerdenGeloeschtOhneDassSichDerSaldoAendert()
    {
        await PlaeneAsync();
        var vorherUebersicht = (await Saldo.UebersichtAsync(2027, 3)).ToDictionary(z => z.PersonId);
        var vorherVortrag = await Saldo.VortragAsync(2027, 4);

        // Am 01.03.2029 werden nur noch 2027 und 2028 (rückwirkend 2 Kalenderjahre) sowie die Zukunft aufbewahrt.
        _u.Zeit.Jetzt = new DateTime(2029, 3, 1, 8, 0, 0);
        var bericht = await Aufbewahrung.BereinigenAsync();
        Assert.Equal(D(2027, 1, 1), bericht.Stichtag);
        Assert.Equal(62, bericht.Plandaten.Dienste);
        Assert.Equal(1, bericht.Plandaten.Abwesenheiten);

        await using (var db = _u.NeuerDbContext())
        {
            Assert.False(await db.Dienste.AnyAsync(d => d.Datum < D(2027, 1, 1)));
            Assert.False(await db.MonatsSalden.AnyAsync(s => s.Jahr == 2026));
            Assert.True(await db.Dienste.AnyAsync(d => d.Datum.Month == 1));
            Assert.NotEmpty(await db.SaldoUebertraege.ToListAsync());
        }

        var nachher = (await Saldo.UebersichtAsync(2027, 3)).ToDictionary(z => z.PersonId);
        var nachherVortrag = await Saldo.VortragAsync(2027, 4);
        foreach (var (id, z) in vorherUebersicht)
        {
            Assert.Equal(z.Jahressaldo, nachher[id].Jahressaldo, 10);
            Assert.Equal(z.SaldoVorMonat, nachher[id].SaldoVorMonat, 10);
            Assert.Equal(z.Uebertrag, nachher[id].Uebertrag, 10);
            Assert.Equal(vorherVortrag[id].Saldo, nachherVortrag[id].Saldo, 10);
        }

        // Zweiter Lauf: nichts mehr zu löschen, Übertrag bleibt stabil.
        var zweiter = await Aufbewahrung.BereinigenAsync();
        Assert.False(zweiter.EtwasGeaendert);
        Assert.Equal(vorherVortrag.Values.Sum(v => v.Saldo), (await Saldo.VortragAsync(2027, 4)).Values.Sum(v => v.Saldo), 10);
    }

    [Fact]
    public async Task P31_EhemaligeWerdenNachEinemJahrGeloeschtOderMitRestdienstenAnonymisiert()
    {
        var team = await PlaeneAsync();
        var mitDiensten = team[1];
        var ohneDienste = (await _u.Get<IPersonRepository>().AddAsync(new Person { Kuerzel = "OHNE", Name = "Ohne Dienste", KannGyn = true, PensumProzent = 50 }));
        var ausgetreten = (await _u.Get<IPersonRepository>().AddAsync(new Person { Kuerzel = "AUS", KannGyn = true, PensumProzent = 50, Austrittsdatum = D(2027, 6, 30) }));

        // Deaktivierung am 01.04.2027.
        _u.Zeit.Jetzt = new DateTime(2027, 4, 1, 8, 0, 0);
        foreach (var p in new[] { mitDiensten, ohneDienste })
        {
            var x = (await _u.Get<IPersonRepository>().GetAsync(p.Id))!;
            x.Aktiv = false;
            x.Name = "Echter Name";
            x.Bemerkung = "Notiz";
            Assert.True((await _u.Personen.SpeichernAsync(x)).Erfolg);
        }
        await _u.Get<AbwesenheitService>().SpeichernAsync(new Absence { PersonId = mitDiensten.Id, Von = D(2027, 5, 1), Bis = D(2027, 5, 3), Typ = AbwesenheitsTyp.Urlaub });

        // Vor Ablauf eines Jahres bleibt alles erhalten.
        _u.Zeit.Jetzt = new DateTime(2028, 3, 31, 8, 0, 0);
        var frueh = await Aufbewahrung.BereinigenAsync();
        Assert.Equal(0, frueh.PersonenGeloescht + frueh.PersonenAnonymisiert);

        _u.Zeit.Jetzt = new DateTime(2028, 4, 1, 8, 0, 0);
        var bericht = await Aufbewahrung.BereinigenAsync();
        Assert.Equal(1, bericht.PersonenGeloescht);
        Assert.Equal(1, bericht.PersonenAnonymisiert);

        var repo = _u.Get<IPersonRepository>();
        Assert.Null(await repo.GetAsync(ohneDienste.Id));
        var anonym = (await repo.GetAsync(mitDiensten.Id))!;
        Assert.Equal($"Ehemalig-{mitDiensten.Id}", anonym.Kuerzel);
        Assert.Null(anonym.Name);
        Assert.Null(anonym.Bemerkung);
        Assert.True(await repo.HatDiensteAsync(mitDiensten.Id));
        Assert.DoesNotContain(await _u.Get<IAbsenceRepository>().GetAllAsync(), a => a.PersonId == mitDiensten.Id);
        Assert.DoesNotContain((await _u.Get<ISaldoRepository>().GetAllAsync()), s => s.PersonId == mitDiensten.Id);

        // Austritt 30.06.2027 → Löschung ab 30.06.2028.
        Assert.NotNull(await repo.GetAsync(ausgetreten.Id));
        _u.Zeit.Jetzt = new DateTime(2028, 6, 30, 8, 0, 0);
        await Aufbewahrung.BereinigenAsync();
        Assert.Null(await repo.GetAsync(ausgetreten.Id));

        // Erneuter Lauf anonymisiert nicht doppelt.
        Assert.Equal(0, (await Aufbewahrung.BereinigenAsync()).PersonenAnonymisiert);
    }

    [Fact]
    public async Task UI036_ErststartLegtKeineSicherungAnZweiterStartGenauEine()
    {
        var verzeichnis = Path.Combine(Path.GetTempPath(), "dienstplan-tests", Guid.NewGuid().ToString("N"));
        var optionen = new DatenbankOptionen(Path.Combine(verzeichnis, "start.db"), Path.Combine(verzeichnis, "Sicherungen"));
        var services = new ServiceCollection().AddSingleton<IZeitgeber>(_u.Zeit).AddDienstplanApplication().AddDienstplanInfrastructure(optionen).BuildServiceProvider();
        try
        {
            var erster = await services.GetRequiredService<ProgrammStart>().AusfuehrenAsync();
            Assert.True(erster.NeueDatenbank);
            Assert.Null(erster.Gesichert);
            Assert.Empty(services.GetRequiredService<IBackupService>().VorhandeneSicherungen());

            var zweiter = await services.GetRequiredService<ProgrammStart>().AusfuehrenAsync();
            Assert.False(zweiter.NeueDatenbank);
            Assert.NotNull(zweiter.Gesichert);
            Assert.NotNull(zweiter.Aufbewahrung);
            Assert.Single(services.GetRequiredService<IBackupService>().VorhandeneSicherungen());
        }
        finally
        {
            await services.DisposeAsync();
            SqliteConnection.ClearAllPools();
            try { Directory.Delete(verzeichnis, recursive: true); } catch (IOException) { }
        }
    }
}

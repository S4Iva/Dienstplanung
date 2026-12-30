using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Integration;

public class DatenbankTests : IAsyncLifetime
{
    private readonly TestUmgebung _u = new();
    public Task InitializeAsync() => _u.InitializeAsync();
    public Task DisposeAsync() => _u.DisposeAsync();

    private async Task<(Duty Duty, List<Duty> Alle)> PlanMaerzAsync(int team = 16)
    {
        await _u.LegeTeamAnAsync(team);
        var r = await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 7);
        Assert.True(r.Durchgefuehrt, r.Meldung);
        var plan = await _u.Get<IPlanRepository>().GetAktuellePlanVersionAsync(2027, 3);
        return (plan!.Duties.First(d => d.Datum == D(2027, 3, 15) && d.Diensttyp == Diensttyp.Gyn), plan.Duties);
    }

    [Fact]
    public async Task T39_ManuelleAusnahmenWerdenProtokolliert()
    {
        var (duty, alle) = await PlanMaerzAsync();
        // Person suchen, deren Zuweisung nur weiche Regeln oder die Folgewochenendregel verletzt.
        var personen = await _u.Personen.AlleAsync();
        int? kandidat = null;
        foreach (var p in personen.Where(p => p.Id != duty.PersonId))
        {
            var pr = await _u.Dienstplan.PruefeAenderungAsync(duty.Id, p.Id);
            if (!pr.IstBlockiert && pr.BenoetigtBestaetigung) { kandidat = p.Id; break; }
        }
        Assert.NotNull(kandidat);

        var ohne = await _u.Dienstplan.AendereDienstAsync(duty.Id, kandidat, "Test", warnungenBestaetigt: false, wochenendAusnahmeBestaetigt: false);
        Assert.False(ohne.Durchgefuehrt);
        Assert.NotEmpty(ohne.Warnungen);

        var mit = await _u.Dienstplan.AendereDienstAsync(duty.Id, kandidat, "Absprache im Team", warnungenBestaetigt: true, wochenendAusnahmeBestaetigt: true);
        Assert.True(mit.Durchgefuehrt, mit.Meldung);

        await using var db = _u.NeuerDbContext();
        var log = await db.Protokoll.SingleAsync(c => c.DutyId == duty.Id);
        Assert.Equal(AenderungsAktion.ManuellZugewiesen, log.Aktion);
        Assert.Equal(duty.PersonId, log.AltePersonId);
        Assert.Equal(kandidat, log.NeuePersonId);
        Assert.Equal("Absprache im Team", log.Begruendung);
        Assert.False(string.IsNullOrWhiteSpace(log.Regelwarnungen));
        Assert.Contains("bestätigt", log.BestaetigteAusnahmen);
        var gespeichert = await db.Dienste.SingleAsync(d => d.Id == duty.Id);
        Assert.True(gespeichert.ManuellGeaendert);
        Assert.Equal(kandidat, gespeichert.PersonId);
    }

    [Fact]
    public async Task FolgewochenendAusnahmeWirdGesondertProtokolliert()
    {
        await _u.LegeTeamAnAsync(16);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 3);
        var plan = (await _u.Get<IPlanRepository>().GetAktuellePlanVersionAsync(2027, 3))!;
        Duty? samstag = null;
        Duty? vorher = null;
        foreach (var ziel in plan.Duties.Where(d => d.Datum >= D(2027, 3, 12) && d.Datum <= D(2027, 3, 14)))
        foreach (var quelle in plan.Duties.Where(d => d.Datum >= D(2027, 3, 5) && d.Datum <= D(2027, 3, 7) && d.PersonId.HasValue))
        {
            var pr = await _u.Dienstplan.PruefeAenderungAsync(ziel.Id, quelle.PersonId);
            if (!pr.IstBlockiert && pr.BenoetigtWochenendAusnahme) { samstag = ziel; vorher = quelle; break; }
        }
        Assert.NotNull(samstag);
        Assert.NotNull(vorher);

        var ohne = await _u.Dienstplan.AendereDienstAsync(samstag.Id, vorher.PersonId, "Notfall", true, wochenendAusnahmeBestaetigt: false);
        Assert.False(ohne.Durchgefuehrt);
        var mit = await _u.Dienstplan.AendereDienstAsync(samstag.Id, vorher.PersonId, "Notfall", true, wochenendAusnahmeBestaetigt: true);
        Assert.True(mit.Durchgefuehrt);

        await using var db = _u.NeuerDbContext();
        Assert.Contains("Folgewochenend", (await db.Protokoll.SingleAsync(c => c.DutyId == samstag.Id)).BestaetigteAusnahmen);
    }

    [Fact]
    public async Task T41_TauschErfolgtErstNachBestaetigung()
    {
        var (duty, alle) = await PlanMaerzAsync();
        var vorschlaege = await _u.Dienstplan.TauschVorschlaegeAsync(duty.Id);
        Assert.NotEmpty(vorschlaege);
        var t = vorschlaege[0];
        var gegen = alle.Single(d => d.Id == t.GegenDutyId);

        var ohne = await _u.Dienstplan.TauscheAsync(duty.Id, gegen.Id, "Tausch", tauschBestaetigt: false, warnungenBestaetigt: true);
        Assert.False(ohne.Durchgefuehrt);
        await using (var db = _u.NeuerDbContext())
        {
            Assert.Equal(duty.PersonId, (await db.Dienste.SingleAsync(d => d.Id == duty.Id)).PersonId);
            Assert.False(await db.Protokoll.AnyAsync(c => c.Aktion == AenderungsAktion.Getauscht));
        }

        var mit = await _u.Dienstplan.TauscheAsync(duty.Id, gegen.Id, "Tausch", tauschBestaetigt: true, warnungenBestaetigt: true, alsAusfall: true);
        Assert.True(mit.Durchgefuehrt, mit.Meldung + string.Join(";", mit.Harte));
        await using (var db = _u.NeuerDbContext())
        {
            Assert.Equal(gegen.PersonId, (await db.Dienste.SingleAsync(d => d.Id == duty.Id)).PersonId);
            Assert.Equal(duty.PersonId, (await db.Dienste.SingleAsync(d => d.Id == gegen.Id)).PersonId);
            Assert.Equal(2, await db.Protokoll.CountAsync(c => c.Aktion == AenderungsAktion.Getauscht));
            Assert.True(await db.Abwesenheiten.AnyAsync(a => a.PersonId == duty.PersonId && a.Typ == AbwesenheitsTyp.Ausfall && a.Von == duty.Datum));
        }
    }

    [Fact]
    public async Task AusfallMitErsatzBeruecksichtigtRegelnUndProtokolliert()
    {
        var (duty, _) = await PlanMaerzAsync();
        var vorschlaege = await _u.Dienstplan.ErsatzVorschlaegeAsync(duty.Id);
        Assert.NotEmpty(vorschlaege);
        Assert.DoesNotContain(vorschlaege, v => v.PersonId == duty.PersonId);

        var ersatz = vorschlaege[0];
        var r = await _u.Dienstplan.AusfallErsetzenAsync(duty.Id, ersatz.PersonId, "Kurzfristig", true, false);
        Assert.True(r.Durchgefuehrt, r.Meldung);

        await using var db = _u.NeuerDbContext();
        var log = await db.Protokoll.SingleAsync(c => c.DutyId == duty.Id);
        Assert.Equal(AenderungsAktion.Ersetzt, log.Aktion);
        Assert.True(await db.Abwesenheiten.AnyAsync(a => a.PersonId == duty.PersonId && a.Typ == AbwesenheitsTyp.Ausfall));

        // Die ausgefallene Person kann nicht wieder eingesetzt werden.
        var zurueck = await _u.Dienstplan.PruefeAenderungAsync(duty.Id, duty.PersonId);
        Assert.True(zurueck.IstBlockiert);
    }

    [Fact]
    public async Task T43_OffeneDiensteWerdenKorrektGespeichert()
    {
        await _u.LegeTeamAnAsync(8, _ => P(0, gh: false));
        var r = await _u.Dienstplan.GeneriereAsync(2027, 2, seed: 1);
        Assert.True(r.Durchgefuehrt);

        await using var db = _u.NeuerDbContext();
        var gh = await db.Dienste.Where(d => d.Diensttyp == Diensttyp.Geburtshilfe).ToListAsync();
        Assert.Equal(28, gh.Count);
        Assert.All(gh, d =>
        {
            Assert.Equal(DienstStatus.Offen, d.Status);
            Assert.Null(d.PersonId);
            Assert.False(string.IsNullOrWhiteSpace(d.OffenGrund));
        });

        var monat = await _u.Dienstplan.LadeMonatAsync(2027, 2);
        Assert.Equal(28, monat.Tage.Count);
        Assert.True(monat.OffeneDienste >= 28);
    }

    [Fact]
    public async Task T44_KeineDoppeltenDienstDatensaetzeAuchBeiNeugenerierung()
    {
        await _u.LegeTeamAnAsync(16);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 2);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 3);

        var aktiv = await _u.Get<IPlanRepository>().GetDutiesAsync(D(2027, 3, 1), D(2027, 3, 31));
        Assert.Equal(62, aktiv.Count);
        Assert.Equal(62, aktiv.Select(d => (d.Datum, d.Diensttyp)).Distinct().Count());

        await using var db = _u.NeuerDbContext();
        Assert.Equal(2, await db.PlanVersionen.CountAsync(p => p.Status == PlanStatus.Archiviert));
        var version = await db.PlanVersionen.FirstAsync(p => p.Status != PlanStatus.Archiviert);
        Assert.Equal(3, version.Seed);

        // Eindeutiger Index verhindert doppelte Datensätze auch auf Datenbankebene.
        db.Dienste.Add(new Duty { Datum = D(2027, 3, 1), Diensttyp = Diensttyp.Gyn, PlanVersionId = version.Id, Status = DienstStatus.Offen });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task T45_DatenbankbeziehungenBleibenKonsistent()
    {
        await PlanMaerzAsync();
        await using var db = _u.NeuerDbContext();

        // Person mit Diensten kann nicht physisch gelöscht werden (FK Restrict).
        var mitDienst = await db.Dienste.Where(d => d.PersonId != null).Select(d => d.PersonId!.Value).FirstAsync();
        db.Personen.Remove(await db.Personen.SingleAsync(p => p.Id == mitDienst));
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Dienst mit unbekannter Person wird abgelehnt.
        var version = await db.PlanVersionen.FirstAsync();
        db.Dienste.Add(new Duty { Datum = D(2027, 4, 1), Diensttyp = Diensttyp.Gyn, PlanVersionId = version.Id, PersonId = 9999, Status = DienstStatus.Besetzt });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Abwesenheit ohne Person wird abgelehnt.
        db.Abwesenheiten.Add(new Absence { PersonId = 9999, Von = D(2027, 4, 1), Bis = D(2027, 4, 2), Typ = AbwesenheitsTyp.Urlaub });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Kürzel ist eindeutig (ohne Groß-/Kleinschreibung).
        db.Personen.Add(new Person { Kuerzel = "k01", KannGyn = true, PensumProzent = 100 });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Mindestens eine Qualifikation (Check-Constraint).
        db.Personen.Add(new Person { Kuerzel = "NEU", PensumProzent = 100 });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.ChangeTracker.Clear();

        // Jede Planversion besitzt genau zwei Dienste pro Tag.
        var proTag = await db.Dienste.Where(d => d.PlanVersionId == version.Id).GroupBy(d => d.Datum).Select(g => g.Count()).Distinct().ToListAsync();
        Assert.Equal([2], proTag);
    }

    [Fact]
    public async Task FreigegebenerPlanWirdNichtUnbemerktUeberschrieben()
    {
        await PlanMaerzAsync();
        Assert.True((await _u.Dienstplan.FreigebenAsync(2027, 3)).Erfolg);

        var ohne = await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 99);
        Assert.False(ohne.Durchgefuehrt);
        Assert.True(ohne.BestaetigungErforderlich);
        Assert.Equal(7, (await _u.Dienstplan.LadeMonatAsync(2027, 3)).Seed);

        var mit = await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 99, freigegebenenPlanUeberschreiben: true);
        Assert.True(mit.Durchgefuehrt);
        Assert.Equal(99, (await _u.Dienstplan.LadeMonatAsync(2027, 3)).Seed);
    }

    [Fact]
    public async Task NeugenerierungBehaeltManuelleAenderungenUndBeruecksichtigtVormonat()
    {
        await _u.LegeTeamAnAsync(16);
        await _u.Dienstplan.GeneriereAsync(2027, 2, seed: 5);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 5);
        var plan = (await _u.Get<IPlanRepository>().GetAktuellePlanVersionAsync(2027, 3))!;
        var duty = plan.Duties.First(d => d.Datum == D(2027, 3, 20) && d.Diensttyp == Diensttyp.Geburtshilfe);
        var ersatz = (await _u.Dienstplan.ErsatzVorschlaegeAsync(duty.Id))[0];
        Assert.True((await _u.Dienstplan.AendereDienstAsync(duty.Id, ersatz.PersonId, "Wunsch", true, false)).Durchgefuehrt);

        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 6);
        var neu = await _u.Dienstplan.LadeMonatAsync(2027, 3);
        var tag = neu.Tage.Single(t => t.Datum == D(2027, 3, 20));
        Assert.Equal(ersatz.PersonId, tag.Geburtshilfe!.PersonId);
        Assert.True(tag.Geburtshilfe.ManuellGeaendert);

        // Ruhetag über die Monatsgrenze: wer am 28.02. Dienst hat, hat am 01.03. keinen.
        var feb = await _u.Dienstplan.LadeMonatAsync(2027, 2);
        var letzter = feb.Tage[^1];
        var ersterMaerz = neu.Tage[0];
        var ids = new[] { letzter.Gyn?.PersonId, letzter.Geburtshilfe?.PersonId }.OfType<int>().ToHashSet();
        Assert.DoesNotContain(ersterMaerz.Gyn?.PersonId ?? -1, ids);
        Assert.DoesNotContain(ersterMaerz.Geburtshilfe?.PersonId ?? -1, ids);
    }

    [Fact]
    public async Task PersonMitDienstenWirdDeaktiviertStattGeloescht()
    {
        var (duty, _) = await PlanMaerzAsync();
        var r = await _u.Personen.LoeschenAsync(duty.PersonId!.Value);
        Assert.True(r.Erfolg);
        var p = await _u.Get<IPersonRepository>().GetAsync(duty.PersonId.Value);
        Assert.NotNull(p);
        Assert.False(p.Aktiv);

        var ohneDienste = await _u.Get<IPersonRepository>().AddAsync(new Person { Kuerzel = "LOS", KannGyn = true, PensumProzent = 50 });
        await _u.Personen.LoeschenAsync(ohneDienste.Id);
        Assert.Null(await _u.Get<IPersonRepository>().GetAsync(ohneDienste.Id));

        // Deaktivierte Person wird nicht mehr eingeplant.
        await _u.Dienstplan.GeneriereAsync(2027, 4, seed: 1);
        var april = await _u.Dienstplan.LadeMonatAsync(2027, 4);
        Assert.DoesNotContain(april.Tage, t => t.Gyn?.PersonId == p.Id || t.Geburtshilfe?.PersonId == p.Id);
    }

    [Fact]
    public async Task PersonenvalidierungPrueftKuerzelUndQualifikation()
    {
        await _u.LegeTeamAnAsync(1);
        Assert.False((await _u.Personen.SpeichernAsync(new Person { Kuerzel = "k01", KannGyn = true, PensumProzent = 100 })).Erfolg);
        Assert.False((await _u.Personen.SpeichernAsync(new Person { Kuerzel = "XY", PensumProzent = 100 })).Erfolg);
        Assert.True((await _u.Personen.SpeichernAsync(new Person { Kuerzel = "XY", KannGeburtshilfe = true, PensumProzent = 60 })).Erfolg);
    }

    [Fact]
    public async Task UI001_AbwesenheitNachPlanungMeldetBetroffeneDiensteUndMarkiertKonflikt()
    {
        var (duty, _) = await PlanMaerzAsync();
        var person = duty.PersonId!.Value;
        var abw = _u.Get<AbwesenheitService>();

        // Frei-Wunsch sperrt nicht → kein Konflikt.
        var wunsch = await abw.SpeichernAsync(new Absence { PersonId = person, Von = D(2027, 3, 15), Bis = D(2027, 3, 15), Typ = AbwesenheitsTyp.FreiWunsch });
        Assert.Empty(wunsch.BetroffeneDienste);

        var r = await abw.SpeichernAsync(new Absence { PersonId = person, Von = D(2027, 3, 14), Bis = D(2027, 3, 16), Typ = AbwesenheitsTyp.Urlaub });
        Assert.True(r.Erfolg);
        var betroffen = Assert.Single(r.BetroffeneDienste);
        Assert.Equal(duty.Id, betroffen.Id);
        Assert.Contains("Urlaub", betroffen.Konflikt);

        // Monatsplanung markiert den Dienst mit Text und Symbol, nicht nur farblich.
        var maerz = await _u.Dienstplan.LadeMonatAsync(2027, 3, mitKonflikten: true);
        var gyn = maerz.Tage.Single(t => t.Datum == D(2027, 3, 15)).Gyn!;
        Assert.Contains("Urlaub", gyn.Konflikt);
        Assert.StartsWith(DienstDtoSymbol, gyn.Anzeige);
        Assert.Contains("Konflikt: ", gyn.Tooltip);

        // Abgebrochener Ausfall-Dialog: Konflikt bleibt als Planungswarnung im Dashboard (laufender + Folgemonat).
        _u.Zeit.Jetzt = new DateTime(2027, 2, 25, 8, 0, 0);
        var dashboard = await _u.Get<AuswertungService>().DashboardAsync();
        Assert.Contains(dashboard.Warnungen, w => w.StartsWith("15.03.2027 Gyn: Konflikt") && w.Contains("Urlaub"));

        // Ersatz über den Ausfall-Dialog: kein zusätzlicher Ausfall-Eintrag, Konflikt behoben.
        var ersatz = (await _u.Dienstplan.ErsatzVorschlaegeAsync(duty.Id))[0];
        var e = await _u.Dienstplan.AusfallErsetzenAsync(duty.Id, ersatz.PersonId, "Urlaub", true, false, ausfallEintragAnlegen: false);
        Assert.True(e.Durchgefuehrt, e.Meldung);
        Assert.DoesNotContain(await _u.Get<IAbsenceRepository>().GetAllAsync(), a => a.Typ == AbwesenheitsTyp.Ausfall);
        Assert.Null((await _u.Dienstplan.LadeMonatAsync(2027, 3, mitKonflikten: true)).Tage.Single(t => t.Datum == D(2027, 3, 15)).Gyn!.Konflikt);
    }

    private const string DienstDtoSymbol = global::Dienstplan.Application.DTOs.DienstDto.SymbolKonflikt;

    [Fact]
    public async Task P31_GenerierenNurSolangeDerMonatNichtBegonnenHat()
    {
        await PlanMaerzAsync();
        var vorher = (await _u.Dienstplan.LadeMonatAsync(2027, 3)).PlanVersionId;

        _u.Zeit.Jetzt = new DateTime(2027, 2, 28, 23, 0, 0);
        Assert.Null(_u.Dienstplan.GenerierenGesperrtGrund(2027, 3));

        _u.Zeit.Jetzt = new DateTime(2027, 3, 1, 0, 1, 0);
        Assert.NotNull(_u.Dienstplan.GenerierenGesperrtGrund(2027, 3));
        var r = await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 2, freigegebenenPlanUeberschreiben: true);
        Assert.False(r.Durchgefuehrt);
        Assert.False(r.BestaetigungErforderlich);
        Assert.Contains("begonnen", r.Meldung);

        // Kein Dienst (auch keiner vor heute) wurde verändert, keine neue Planversion.
        Assert.Equal(vorher, (await _u.Dienstplan.LadeMonatAsync(2027, 3)).PlanVersionId);
        await using var db = _u.NeuerDbContext();
        Assert.Equal(1, await db.PlanVersionen.CountAsync(p => p.Jahr == 2027 && p.Monat == 3));

        // Manuelle Änderungen bleiben im begonnenen Monat möglich.
        Assert.Null(_u.Dienstplan.GenerierenGesperrtGrund(2027, 4));
    }

    [Fact]
    public async Task UI002_GenerierenOhneAktivePersonenLegtKeinePlanVersionAn()
    {
        var r = await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        Assert.False(r.Durchgefuehrt);
        Assert.True(r.PersonenFehlen);
        await using var db = _u.NeuerDbContext();
        Assert.Equal(0, await db.PlanVersionen.CountAsync());
    }

    [Fact]
    public async Task UI003_KandidatenPruefungSortiertZulaessigeZuerstUndNenntSperrgrund()
    {
        var (duty, _) = await PlanMaerzAsync();
        var urlaub = (await _u.Personen.AlleAsync()).First(p => p.Id != duty.PersonId);
        await _u.Get<AbwesenheitService>().SpeichernAsync(new Absence { PersonId = urlaub.Id, Von = D(2027, 3, 15), Bis = D(2027, 3, 15), Typ = AbwesenheitsTyp.Urlaub });

        var liste = await _u.Dienstplan.KandidatenPruefungAsync(duty.Id, ausfall: false);
        Assert.DoesNotContain(liste, k => k.PersonId == duty.PersonId);
        Assert.True(liste[0].Zulaessig);
        Assert.Equal(0, liste[0].Warnungen);
        var gesperrt = liste.Single(k => k.PersonId == urlaub.Id);
        Assert.False(gesperrt.Zulaessig);
        Assert.Equal("Urlaub", gesperrt.Sperrgrund);
        Assert.Contains("gesperrt: Urlaub", gesperrt.Text);

        // Reihenfolge: zulässig ohne Warnung → mit Warnungen/Ausnahme → gesperrt.
        var stufen = liste.Select(k => !k.Zulaessig ? 3 : k.FolgewochenendeAusnahme ? 2 : k.Warnungen > 0 ? 1 : 0).ToList();
        Assert.Equal(stufen.OrderBy(x => x), stufen);
    }

    [Fact]
    public async Task P31_DeaktivierungSetztDatumMeldetKuenftigeDiensteUndBlendetAus()
    {
        var (duty, _) = await PlanMaerzAsync();
        var p = (await _u.Get<IPersonRepository>().GetAsync(duty.PersonId!.Value))!;
        p.Aktiv = false;
        var r = await _u.Personen.SpeichernAsync(p);
        Assert.True(r.Erfolg);
        Assert.NotEmpty(r.BetroffeneDienste);
        Assert.All(r.BetroffeneDienste, d => Assert.Equal(p.Id, d.PersonId));

        var gespeichert = (await _u.Get<IPersonRepository>().GetAsync(p.Id))!;
        Assert.Equal(DateOnly.FromDateTime(_u.Zeit.Jetzt), gespeichert.DeaktiviertAm);
        Assert.DoesNotContain(await _u.Personen.AuswahlAsync(), x => x.Id == p.Id);
        Assert.Contains(await _u.Personen.AuswahlAsync(ehemaligeAnzeigen: true), x => x.Id == p.Id);

        gespeichert.Aktiv = true;
        await _u.Personen.SpeichernAsync(gespeichert);
        Assert.Null((await _u.Get<IPersonRepository>().GetAsync(p.Id))!.DeaktiviertAm);
    }

    [Fact]
    public async Task P31_NameUndBemerkungWerdenGespeichert()
    {
        var r = await _u.Personen.SpeichernAsync(new Person { Kuerzel = "NB", Name = "  Nora Beispiel ", Bemerkung = "Teamleitung", KannGyn = true, PensumProzent = 80, ErfahrenGyn = true });
        Assert.True(r.Erfolg);
        var p = (await _u.Get<IPersonRepository>().GetAsync(r.Id))!;
        Assert.Equal("Nora Beispiel", p.Name);
        Assert.Equal("Teamleitung", p.Bemerkung);
        Assert.True(p.ErfahrenGyn);
        Assert.False(p.ErfahrenGeburtshilfe);
        Assert.False((await _u.Personen.SpeichernAsync(new Person { Kuerzel = "LANG", Name = new string('x', 101), KannGyn = true, PensumProzent = 50 })).Erfolg);
    }
}

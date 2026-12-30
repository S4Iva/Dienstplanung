using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Integration;

public class FeiertagsVerteilungServiceTests : IAsyncLifetime
{
    private readonly TestUmgebung _u = new();
    public Task InitializeAsync() => _u.InitializeAsync();
    public Task DisposeAsync() => _u.DisposeAsync();

    private async Task FeiertageAnlegenAsync()
    {
        var fs = _u.Get<FeiertagService>();
        foreach (var (d, n) in new[] { (D(2027, 1, 1), "Neujahr"), (D(2027, 1, 6), "Heilige Drei Könige"), (D(2027, 3, 26), "Karfreitag"), (D(2027, 3, 29), "Ostermontag") })
            Assert.True((await fs.SpeichernAsync(new Holiday { Datum = d, Bezeichnung = n })).Erfolg);
    }

    [Fact]
    public async Task VerteilungWirdVonDerMonatsplanungUebernommen()
    {
        await _u.LegeTeamAnAsync(16);
        await FeiertageAnlegenAsync();
        var r = await _u.Get<FeiertagsVerteilungService>().VerteileAsync(2027, seed: 5);
        Assert.True(r.Durchgefuehrt, r.Meldung);
        Assert.Equal(8, r.Zuteilungen.Count(z => z.Person is not null));

        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        var maerz = await _u.Dienstplan.LadeMonatAsync(2027, 3);
        foreach (var z in r.Zuteilungen.Where(z => z.Datum.Month == 3))
        {
            var tag = maerz.Tage.Single(t => t.Datum == z.Datum);
            var dienst = z.Typ == Diensttyp.Gyn ? tag.Gyn : tag.Geburtshilfe;
            Assert.Equal(z.Person, dienst!.PersonKuerzel);
            Assert.False(dienst.ManuellGeaendert);
        }

        var nachPlanung = await _u.Get<FeiertagsVerteilungService>().LadeAsync(2027);
        Assert.All(nachPlanung.Where(z => z.Datum.Month == 3), z => Assert.True(z.Geplant));
    }

    [Fact]
    public async Task SpaeterEingetragenerUrlaubHebtZuteilungAuf()
    {
        await _u.LegeTeamAnAsync(16);
        await FeiertageAnlegenAsync();
        var r = await _u.Get<FeiertagsVerteilungService>().VerteileAsync(2027, seed: 5);
        var ostermontag = r.Zuteilungen.First(z => z.Datum == D(2027, 3, 29) && z.Typ == Diensttyp.Gyn);
        var person = (await _u.Personen.AlleAsync()).Single(p => p.Kuerzel == ostermontag.Person);
        await _u.Get<AbwesenheitService>().SpeichernAsync(new Absence { PersonId = person.Id, Von = D(2027, 3, 29), Bis = D(2027, 3, 29), Typ = AbwesenheitsTyp.Urlaub });

        var g = await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        Assert.Contains(g.Hinweise, h => h.Contains("entfällt") && h.Contains(person.Kuerzel));
        var tag = (await _u.Dienstplan.LadeMonatAsync(2027, 3)).Tage.Single(t => t.Datum == D(2027, 3, 29));
        Assert.NotEqual(person.Id, tag.Gyn!.PersonId);
    }

    [Theory]
    [InlineData(KalenderAnsicht.Monat)]
    [InlineData(KalenderAnsicht.Quartal)]
    [InlineData(KalenderAnsicht.Halbjahr)]
    [InlineData(KalenderAnsicht.Jahr)]
    public async Task KalenderZeigtFeiertageUndZuteilungenAuchOhnePlan(KalenderAnsicht ansicht)
    {
        await _u.LegeTeamAnAsync(16);
        await FeiertageAnlegenAsync();
        await _u.Get<FeiertagsVerteilungService>().VerteileAsync(2027, seed: 5);

        var monate = await _u.Dienstplan.KalenderAsync(2027, 1, (int)ansicht);
        Assert.Equal((int)ansicht, monate.Count);
        var januar = monate[0];
        Assert.False(januar.Geplant);
        Assert.Equal(4, januar.Zellen.TakeWhile(z => z is null).Count()); // 01.01.2027 = Freitag
        var neujahr = januar.Zellen.OfType<KalenderTagDto>().Single(t => t.Tag == 1);
        Assert.True(neujahr.IstFeiertag);
        Assert.True(neujahr.IstVorgabe);
        Assert.NotNull(neujahr.Gyn);
        Assert.Equal(2, januar.Zellen.OfType<KalenderTagDto>().Count(t => t.IstFeiertag));
    }

    [Fact]
    public async Task ManuelleZuteilungPrueftHarteRegeln()
    {
        var team = await _u.LegeTeamAnAsync(8);
        await FeiertageAnlegenAsync();
        var svc = _u.Get<FeiertagsVerteilungService>();
        var a = team[0];
        var b = team[1];

        await _u.Get<AbwesenheitService>().SpeichernAsync(new Absence { PersonId = b.Id, Von = D(2027, 3, 29), Bis = D(2027, 3, 29), Typ = AbwesenheitsTyp.Fortbildung });

        Assert.True((await svc.SetzeAsync(D(2027, 3, 29), Diensttyp.Gyn, a.Id)).Erfolg);
        Assert.Equal(a.Id, await svc.AktuelleZuteilungAsync(D(2027, 3, 29), Diensttyp.Gyn));

        // Fortbildung sperrt, dieselbe Person nicht in beiden Diensten, kein Feiertag → abgelehnt.
        Assert.False((await svc.SetzeAsync(D(2027, 3, 29), Diensttyp.Geburtshilfe, b.Id)).Erfolg);
        Assert.False((await svc.SetzeAsync(D(2027, 3, 29), Diensttyp.Geburtshilfe, a.Id)).Erfolg);
        Assert.False((await svc.SetzeAsync(D(2027, 3, 30), Diensttyp.Gyn, a.Id)).Erfolg);

        var kandidaten = await svc.KandidatenAsync(D(2027, 3, 29), Diensttyp.Geburtshilfe);
        Assert.Null(kandidaten[0].PersonId);
        Assert.False(kandidaten.Single(k => k.PersonId == b.Id).Zulaessig);
        Assert.Contains("Fortbildung", kandidaten.Single(k => k.PersonId == b.Id).Grund);

        // Ruhetag zur Zuteilung am Karfreitag ist kein Problem (3 Tage Abstand); entfernen funktioniert.
        Assert.True((await svc.SetzeAsync(D(2027, 3, 29), Diensttyp.Gyn, null)).Erfolg);
        Assert.Null(await svc.AktuelleZuteilungAsync(D(2027, 3, 29), Diensttyp.Gyn));
    }

    [Fact]
    public async Task ManuelleZuteilungImGeplantenMonatWirdAufDienstaenderungVerwiesen()
    {
        var team = await _u.LegeTeamAnAsync(16);
        await FeiertageAnlegenAsync();
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        var r = await _u.Get<FeiertagsVerteilungService>().SetzeAsync(D(2027, 3, 29), Diensttyp.Gyn, team[0].Id);
        Assert.False(r.Erfolg);
        Assert.Contains("bereits geplant", r.Text);

        var kalender = await _u.Dienstplan.KalenderAsync(2027, 3, 1);
        var ostermontag = kalender[0].Zellen.OfType<KalenderTagDto>().Single(t => t.Tag == 29);
        Assert.True(ostermontag.IstGeplant);
        Assert.NotNull(ostermontag.GynDienst);
    }

    [Fact]
    public async Task BadenWuerttembergWirdErgaenztUndNurLeereJahreAutomatischBefuellt()
    {
        var fs = _u.Get<FeiertagService>();
        Assert.True((await fs.SpeichernAsync(new Holiday { Datum = D(2028, 12, 24), Bezeichnung = "Heiligabend (Haus)" })).Erfolg);

        await fs.StandardFeiertageSicherstellenAsync([2027, 2028]);
        var alle = await fs.AlleAsync();
        Assert.Equal(12, alle.Count(f => f.Datum.Year == 2027));
        Assert.Single(alle, f => f.Datum.Year == 2028); // Jahr mit Einträgen bleibt unangetastet

        var r = await fs.BadenWuerttembergUebernehmenAsync(2028);
        Assert.Contains("12", r.Text);
        Assert.Equal(13, (await fs.AlleAsync()).Count(f => f.Datum.Year == 2028));
        Assert.Contains("bereits", (await fs.BadenWuerttembergUebernehmenAsync(2028)).Text);
    }

    [Fact]
    public async Task UebersichtZeigtOffeneTeilweiseZugeteilteUndGeplanteFeiertage()
    {
        var team = await _u.LegeTeamAnAsync(16);
        await _u.Get<FeiertagService>().BadenWuerttembergUebernehmenAsync(2027);
        var svc = _u.Get<FeiertagsVerteilungService>();

        var leer = await svc.UebersichtAsync(2027);
        Assert.Equal(12, leer.Count);
        Assert.All(leer, u => Assert.Equal(FeiertagsStatus.Offen, u.Status));

        Assert.True((await svc.SetzeAsync(D(2027, 1, 6), Diensttyp.Gyn, team[0].Id)).Erfolg);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        var u2 = (await svc.UebersichtAsync(2027)).ToDictionary(u => u.Datum);
        Assert.Equal(FeiertagsStatus.Teilweise, u2[D(2027, 1, 6)].Status);
        // UI-019: „OFFEN“ nur für geplante, unbesetzte Dienste – ungeplante Feiertage sind „nicht zugeteilt“.
        Assert.Equal("– nicht zugeteilt", u2[D(2027, 1, 6)].GeburtshilfeAnzeige);
        Assert.Equal(FeiertagsStatus.Geplant, u2[D(2027, 3, 26)].Status);
        Assert.Equal(FeiertagsStatus.Offen, u2[D(2027, 12, 25)].Status);

        await svc.VerteileAsync(2027, seed: 3);
        Assert.All(await svc.UebersichtAsync(2027), u => Assert.True(u.Status is FeiertagsStatus.Zugeteilt or FeiertagsStatus.Geplant));
    }
}

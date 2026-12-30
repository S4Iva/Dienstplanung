using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Integration;

public class SaldoServiceTests : IAsyncLifetime
{
    private readonly TestUmgebung _u = new();
    public Task InitializeAsync() => _u.InitializeAsync();
    public Task DisposeAsync() => _u.DisposeAsync();

    private SaldoService Saldo => _u.Get<SaldoService>();

    [Fact]
    public async Task UebersichtZeigtAlleWerteUndSaldenSummierenSichAufNull()
    {
        var team = await _u.LegeTeamAnAsync(14, i => P(0, pensum: i % 2 == 0 ? 50 : 100));
        await _u.Get<AbwesenheitService>().SpeichernAsync(new Absence { PersonId = team[0].Id, Von = D(2027, 3, 1), Bis = D(2027, 3, 10), Typ = AbwesenheitsTyp.Urlaub });
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);

        var zeilen = await Saldo.UebersichtAsync(2027, 3);
        Assert.Equal(14, zeilen.Count);
        var mitUrlaub = zeilen.Single(z => z.PersonId == team[0].Id);
        Assert.Equal(21, mitUrlaub.VerfuegbareTage);
        Assert.Contains("Urlaub", mitUrlaub.Abwesenheiten);
        Assert.Equal(62m, Math.Round(zeilen.Sum(z => z.Soll), 10));
        Assert.Equal(62, zeilen.Sum(z => z.Dienste) + (await _u.Dienstplan.LadeMonatAsync(2027, 3)).OffeneDienste);
        Assert.All(zeilen, z => Assert.Equal(z.Dienste - z.Soll, z.Monatssaldo));
        Assert.False(string.IsNullOrWhiteSpace(mitUrlaub.Berechnung));
    }

    [Fact]
    public async Task FreigabeSchreibtSaldoFestUndPensumwechselWirktNichtZurueck()
    {
        var team = await _u.LegeTeamAnAsync(12);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 2);
        await _u.Dienstplan.FreigebenAsync(2027, 3);

        await using (var db = _u.NeuerDbContext())
            Assert.Equal(12, await db.MonatsSalden.CountAsync(s => s.Jahr == 2027 && s.Monat == 3));
        var vorher = (await Saldo.UebersichtAsync(2027, 3)).Single(z => z.PersonId == team[0].Id);
        Assert.True(vorher.Festgeschrieben);

        var p = team[0];
        p.PensumProzent = 50;
        Assert.True((await _u.Personen.SpeichernAsync(p)).Erfolg);

        var nachher = (await Saldo.UebersichtAsync(2027, 3)).Single(z => z.PersonId == p.Id);
        Assert.Equal(100, nachher.PensumProzent);
        Assert.Equal(vorher.Soll, nachher.Soll);
        Assert.Equal(vorher.Jahressaldo, nachher.Jahressaldo);
    }

    [Fact]
    public async Task SaldoWirdOhneRuecksetzungInsNeueJahrUebertragen()
    {
        var team = await _u.LegeTeamAnAsync(12, i => P(0, pensum: i <= 4 ? 50 : 100));
        await _u.Dienstplan.GeneriereAsync(2026, 12, seed: 3);
        await _u.Dienstplan.FreigebenAsync(2026, 12);
        await _u.Dienstplan.GeneriereAsync(2027, 1, seed: 3);

        var dezember = (await Saldo.UebersichtAsync(2026, 12)).ToDictionary(z => z.PersonId);
        var januar = await Saldo.UebersichtAsync(2027, 1);
        var vortrag = await Saldo.VortragAsync(2027, 1);
        Assert.All(januar, z =>
        {
            Assert.Equal(dezember[z.PersonId].Jahressaldo, z.Uebertrag);
            Assert.Equal(z.Uebertrag + z.Monatssaldo, z.Jahressaldo);
            Assert.Equal(dezember[z.PersonId].Jahressaldo, vortrag[z.PersonId].Saldo);
        });
    }

    [Fact]
    public async Task NeueMitarbeitendeStartenMitSaldoNull()
    {
        await _u.LegeTeamAnAsync(12);
        await _u.Dienstplan.GeneriereAsync(2027, 1, seed: 1);
        var neu = new Person { Kuerzel = "NEU", PensumProzent = 100, KannGyn = true, KannGeburtshilfe = true, ErfahrenGyn = true, ErfahrenGeburtshilfe = true, Eintrittsdatum = D(2027, 2, 15) };
        Assert.True((await _u.Personen.SpeichernAsync(neu)).Erfolg);
        var id = (await _u.Get<IPersonRepository>().GetAllAsync()).Single(p => p.Kuerzel == "NEU").Id;

        Assert.Equal(0m, (await Saldo.VortragAsync(2027, 2)).GetValueOrDefault(id).Saldo);
        var feb = (await Saldo.UebersichtAsync(2027, 2)).Single(z => z.PersonId == id);
        Assert.Equal(14, feb.VerfuegbareTage);
        Assert.Equal(0m, feb.Uebertrag);
    }
}

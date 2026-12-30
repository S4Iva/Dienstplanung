using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class ReproduzierbarkeitTests
{
    [Fact]
    public void T42_GleicherSeedErzeugtIdentischeErgebnisse()
    {
        var a = Plane(Eingabe(2027, 5, Team(15), seed: 1234));
        var b = Plane(Eingabe(2027, 5, Team(15), seed: 1234));
        Assert.Equal(a.Dienste, b.Dienste);
        Assert.Equal(1234, a.Seed);

        var c = Plane(Eingabe(2027, 5, Team(15), seed: 98765));
        Assert.NotEqual(a.Dienste.Select(d => d.PersonId), c.Dienste.Select(d => d.PersonId));
    }

    [Fact]
    public void T43_OffeneDiensteWerdenKorrektGespeichert()
    {
        var nurGyn = Enumerable.Range(1, 10).Select(i => P(i, gh: false)).ToList();
        var r = Plane(Eingabe(2027, 2, nurGyn));
        var offen = r.Dienste.Where(d => d.Typ == Diensttyp.Geburtshilfe).ToList();
        Assert.Equal(28, offen.Count);
        Assert.All(offen, d =>
        {
            Assert.Equal(DienstStatus.Offen, d.Status);
            Assert.Null(d.PersonId);
            Assert.False(string.IsNullOrWhiteSpace(d.OffenGrund));
        });
        Assert.All(r.Dienste.Where(d => d.Typ == Diensttyp.Gyn && d.PersonId.HasValue), d => Assert.Equal(DienstStatus.Besetzt, d.Status));
    }

    [Fact]
    public void T44_MonatsplanungErzeugtKeineDoppeltenDienstDatensaetze()
    {
        var fixiert = new[] { new DienstEintrag(D(2027, 3, 10), Diensttyp.Gyn, 3), new DienstEintrag(D(2027, 3, 10), Diensttyp.Gyn, 4) };
        var bestehendImMonat = new[] { new DienstEintrag(D(2027, 3, 12), Diensttyp.Gyn, 5) };
        var e = Eingabe(2027, 3, Team(20), bestehende: bestehendImMonat, fixiert: fixiert);
        var r = Plane(e);
        Assert.Equal(62, r.Dienste.Count);
        Assert.Equal(62, r.Dienste.Select(d => (d.Datum, d.Typ)).Distinct().Count());
        Assert.Contains(r.Dienste, d => d.Datum == D(2027, 3, 10) && d.Typ == Diensttyp.Gyn && d.PersonId == 3 && d.Fixiert);
    }

    [Theory]
    [InlineData(8, 1)]
    [InlineData(10, 2)]
    [InlineData(12, 3)]
    [InlineData(18, 4)]
    public void ZufaelligeTeamsVerletzenNiemalsHarteRegeln(int anzahl, int seed)
    {
        var rnd = new Random(seed);
        var team = Enumerable.Range(1, anzahl).Select(i =>
        {
            var gyn = rnd.Next(4) != 0;
            return P(i, pensum: new[] { 25, 50, 60, 80, 100 }[rnd.Next(5)], gyn: gyn, gh: !gyn || rnd.Next(2) == 0,
                erfGyn: rnd.Next(5) >= 2, erfGh: rnd.Next(5) >= 2, aktiv: rnd.Next(10) != 0);
        }).ToList();
        var abw = team.Where(_ => rnd.Next(3) == 0).Select(p =>
        {
            var von = D(2027, 7, rnd.Next(1, 25));
            return Abw(p.Id, von, von.AddDays(rnd.Next(7)), (AbwesenheitsTyp)rnd.Next(4));
        }).ToList();

        var juni = Plane(Eingabe(2027, 6, team, abw, seed: seed));
        var e = Eingabe(2027, 7, team, abw, bestehende: juni.AlsEintraege().Where(d => d.PersonId.HasValue).ToList(), seed: seed);
        var r = Plane(e);
        Assert.Equal(62, r.Dienste.Count);
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
    }
}

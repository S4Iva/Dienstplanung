using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class MonatsmaximumTests
{
    [Theory]
    [InlineData(100, 4)]
    [InlineData(80, 3)]
    [InlineData(75, 3)]
    [InlineData(60, 2)]
    [InlineData(50, 2)]
    [InlineData(25, 1)]
    [InlineData(20, 0)]
    public void T12_MonatsmaximumWirdKorrektBerechnet(int pensum, int erwartet)
    {
        Assert.Equal(erwartet, MonatsmaximumRegel.Berechne(pensum));
        Assert.Equal(erwartet, P(1, pensum).Monatsmaximum);
    }

    [Fact]
    public void T13_MonatsmaximumWirdEingehaltenSolangeAlternativenExistieren()
    {
        var team = Team(22);
        var r = Plane(Eingabe(2027, 4, team));
        Assert.DoesNotContain(r.Dienste, d => d.Ueberbesetzt);
        Assert.All(r.Dienste.Where(d => d.PersonId.HasValue).GroupBy(d => d.PersonId), g => Assert.True(g.Count() <= 4));
        Assert.DoesNotContain(r.Dienste, d => d.Status == DienstStatus.Offen);
    }

    [Fact]
    public void T14_UeberbesetzungErfolgtWennAlleIhrMaximumErreichtHaben()
    {
        var e = Eingabe(2027, 4, Team(6));
        var r = Plane(e);
        Assert.Contains(r.Dienste, d => d.Ueberbesetzt);
        Assert.True(r.Dienste.Count(d => d.PersonId.HasValue) > 6 * 4, "Monatsmaximum darf nicht allein zu OFFEN führen.");
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
    }

    private static PlanungsKontext AlleAmMaximum(int jahresdiensteA, int jahresdiensteB)
    {
        // Beide Personen haben im März bereits 4 Dienste (Maximum), plus Vorjahresmonate.
        var dienste = new List<DienstEintrag>();
        foreach (var (pid, tage) in new[] { (1, new[] { 1, 4, 7, 22 }), (2, new[] { 2, 5, 8, 24 }) })
            dienste.AddRange(tage.Select(t => new DienstEintrag(D(2027, 3, t), Diensttyp.Gyn, pid)));
        dienste.AddRange(Enumerable.Range(0, jahresdiensteA).Select(i => new DienstEintrag(D(2027, 1, 1).AddDays(i * 3), Diensttyp.Geburtshilfe, 1)));
        dienste.AddRange(Enumerable.Range(0, jahresdiensteB).Select(i => new DienstEintrag(D(2027, 1, 2).AddDays(i * 3), Diensttyp.Geburtshilfe, 2)));
        return PlanungsKontext.Erstelle([P(1), P(2)], dienste: dienste);
    }

    private static readonly DienstSlot Slot = new(D(2027, 3, 15), Diensttyp.Gyn);

    [Fact]
    public void T15_UeberbesetzungBevorzugtDenNiedrigstenSaldo()
    {
        // §26: Bei Überbesetzung entscheidet der relativ niedrigste Saldo (Sainte-Laguë), nicht die absoluten Jahresdienste.
        var ctx = AlleAmMaximum(jahresdiensteA: 10, jahresdiensteB: 5).MitSaldoVortrag(new Dictionary<int, SaldoStand> { [1] = new(10m, 13), [2] = new(10m, 9) });
        for (var seed = 0; seed < 20; seed++)
        {
            var k = KandidatenSuche.Finde(ctx, Slot, new SeededRandomProvider(seed)).Kandidaten;
            Assert.All(k, x => Assert.True(x.MaximumErreicht));
            Assert.Equal(2, k[0].Person.Id);
        }

        // Der Saldo – nicht die absolute Anzahl – entscheidet: P2 hat mehr Jahresdienste, aber den niedrigeren Saldo.
        var saldoEntscheidet = AlleAmMaximum(jahresdiensteA: 2, jahresdiensteB: 8).MitSaldoVortrag(new Dictionary<int, SaldoStand> { [1] = new(10m, 11), [2] = new(10m, 9) });
        Assert.Equal(2, KandidatenSuche.Finde(saldoEntscheidet, Slot, new SeededRandomProvider(1)).Kandidaten[0].Person.Id);
    }

    [Fact]
    public void T16_GleichstandFuehrtZurReproduzierbarenZufallsauswahl()
    {
        var ctx = AlleAmMaximum(7, 7);
        var gewaehlt = new HashSet<int>();
        for (var seed = 0; seed < 40; seed++)
        {
            var erste = KandidatenSuche.Finde(ctx, Slot, new SeededRandomProvider(seed)).Kandidaten[0].Person.Id;
            var zweite = KandidatenSuche.Finde(ctx, Slot, new SeededRandomProvider(seed)).Kandidaten[0].Person.Id;
            Assert.Equal(erste, zweite);
            gewaehlt.Add(erste);
        }
        Assert.Equal([1, 2], gewaehlt.Order());

        Assert.Equal(2, KandidatenSuche.Finde(ctx, Slot, new FesterZufall([5, 1])).Kandidaten[0].Person.Id);
        Assert.Equal(1, KandidatenSuche.Finde(ctx, Slot, new FesterZufall([1, 5])).Kandidaten[0].Person.Id);
    }

    private sealed class FesterZufall(int[] werte) : IRandomProvider
    {
        private int _i;
        public int Seed => 0;
        public int Next(int maxExclusive) => werte[_i++ % werte.Length] % maxExclusive;
    }
}

using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class MonatsmaximumTests
{
    [Theory]
    [InlineData(125, 5)]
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

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(125, true)]
    [InlineData(126, false)]
    public void PensumIstBis125ProzentZulaessig(int pensum, bool gueltig) =>
        Assert.Equal(gueltig, P(1, pensum).Validiere().Count == 0);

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

    [Fact]
    public void SolldiensteWerdenJeZurHaelfteGynUndGeburtshilfeVerteilt()
    {
        // 22 Vollzeitpersonen decken 60 Dienste ohne Überbesetzung ab (Max. 4 → 2 Gyn + 2 Geburtshilfe).
        // Weiche Regel: Am Monatsende darf es ohne Alternative vereinzelt Abweichungen geben.
        foreach (var seed in new[] { 1, 2, 3, 42 })
        {
            var r = Plane(Eingabe(2027, 4, Team(22), seed: seed));
            var abweichend = r.Dienste.Where(d => d.PersonId.HasValue).GroupBy(d => d.PersonId)
                .Count(g => g.Count(d => d.Typ == Diensttyp.Gyn) > 2 || g.Count(d => d.Typ == Diensttyp.Geburtshilfe) > 2);
            Assert.True(abweichend <= 1, $"Seed {seed}: {abweichend} Personen ohne 2+2-Verteilung");
        }
    }

    [Fact]
    public void ErfuellterTypanteilWirdNachrangigBehandeltAberNachMaximumIgnoriert()
    {
        // P1 hat bereits 2 Gyn-Dienste, P2 keinen: Für Gyn wird P2 bevorzugt, für Geburtshilfe bleibt P1 ohne Nachteil.
        var dienste = new[] { 1, 4 }.Select(t => new DienstEintrag(D(2027, 3, t), Diensttyp.Gyn, 1)).ToList();
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: dienste);
        var gyn = KandidatenSuche.Finde(ctx, new DienstSlot(D(2027, 3, 15), Diensttyp.Gyn), new SeededRandomProvider(1)).Kandidaten;
        Assert.True(gyn.Single(k => k.Person.Id == 1).TypAnteilErreicht);
        Assert.Equal(2, gyn[0].Person.Id);
        var gh = KandidatenSuche.Finde(ctx, new DienstSlot(D(2027, 3, 15), Diensttyp.Geburtshilfe), new SeededRandomProvider(1)).Kandidaten;
        Assert.DoesNotContain(gh, k => k.TypAnteilErreicht);

        // Am Maximum (4 Gyn-Dienste) spielt der Typ keine Rolle mehr.
        var amMaximum = AlleAmMaximum(0, 0);
        Assert.All(KandidatenSuche.Finde(amMaximum, Slot, new SeededRandomProvider(1)).Kandidaten, k => Assert.False(k.TypAnteilErreicht));
    }

    [Fact]
    public void EinZusatzdienstProQuartalBleibtOhneWarnung()
    {
        List<RegelVerstoss> Warnungen(params (int Monat, int[] Tage)[] dienste)
        {
            var eintraege = dienste.SelectMany(m => m.Tage.Select(t => new DienstEintrag(D(2027, m.Monat, t), Diensttyp.Gyn, 1)));
            var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: eintraege);
            return WeicheRegeln.Pruefe(ctx, ctx.Person(1)!, new DienstSlot(D(2027, 3, 22), Diensttyp.Gyn));
        }

        // 5. Dienst im März: erster Zusatzdienst im Quartal → keine Warnung.
        Assert.DoesNotContain(Warnungen((3, [1, 4, 7, 10])), v => v.Code == RegelCode.Monatsmaximum);
        // 6. Dienst im März: Kontingent verbraucht → Warnung.
        Assert.Contains(Warnungen((3, [1, 4, 7, 10, 13])), v => v.Code == RegelCode.Monatsmaximum);
        // Zusatzdienst im Februar (gleiches Quartal) → Warnung schon beim 5. Dienst im März.
        Assert.Contains(Warnungen((2, [1, 4, 7, 10, 13]), (3, [1, 4, 7, 10])), v => v.Code == RegelCode.Monatsmaximum);
        // Zusatzdienst in einem anderen Quartal (Dezember) zählt nicht.
        Assert.DoesNotContain(Warnungen((12, [1, 4, 7, 10, 13]), (3, [1, 4, 7, 10])), v => v.Code == RegelCode.Monatsmaximum);
    }

    [Fact]
    public void PlanerMarkiertErstenZusatzdienstProQuartalNichtAlsUeberbesetzt()
    {
        var r = Plane(Eingabe(2027, 4, Team(6)));
        foreach (var g in r.Dienste.Where(d => d.PersonId.HasValue).GroupBy(d => d.PersonId))
        {
            var ueber = g.Count() - 4;
            Assert.Equal(Math.Max(0, ueber - 1), g.Count(d => d.Ueberbesetzt));
        }
    }

    private sealed class FesterZufall(int[] werte) : IRandomProvider
    {
        private int _i;
        public int Seed => 0;
        public int Next(int maxExclusive) => werte[_i++ % werte.Length] % maxExclusive;
    }
}

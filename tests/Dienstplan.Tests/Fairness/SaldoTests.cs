using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Fairness;

/// <summary>§26 Fairer Dienstsaldo.</summary>
public class SaldoTests
{
    [Theory]
    [InlineData(100, 31, 31, 4.0, 4)]
    [InlineData(80, 31, 31, 3.2, 3)]
    [InlineData(50, 15, 30, 1.0, 1)]
    [InlineData(100, 0, 31, 0.0, 0)]
    [InlineData(100, 10, 31, 1.2903225806451612903225806452, 1)]
    public void GrundsollUndMonatsmaximumOhneRundungsverlust(int pensum, int verfuegbar, int tage, double grundsoll, int maximum)
    {
        var g = SollRegel.Grundsoll(pensum, verfuegbar, tage);
        Assert.Equal((decimal)grundsoll, g, 10);
        Assert.Equal(maximum, SollRegel.Monatsmaximum(g));
    }

    [Fact]
    public void AnteiligesSollVerteiltGenauDieAnfallendenDienste()
    {
        // März: 62 Dienste. 100 % ganzer Monat, 50 % ganzer Monat, 100 % mit 11 Tagen Urlaub.
        var team = new[] { P(1, 100), P(2, 50), P(3, 100) };
        var ctx = PlanungsKontext.Erstelle(team, [Abw(3, D(2027, 3, 1), D(2027, 3, 11), AbwesenheitsTyp.Urlaub)]);
        var soll = team.Select(p => SaldoRechner.Soll(ctx, p, 2027, 3)).ToList();

        Assert.Equal(62m, Math.Round(soll.Sum(), 20));
        Assert.Equal(2m, Math.Round(soll[0] / soll[1], 20));
        Assert.Equal(20, SaldoRechner.VerfuegbareTage(ctx, team[2], 2027, 3));
        Assert.Equal(Math.Round(soll[0] * 20 / 31, 20), Math.Round(soll[2], 20));
    }

    [Fact]
    public void FreiWunschMindertDasSollNicht_ElternzeitFzaUndFortbildungSchon()
    {
        var team = new[] { P(1), P(2), P(3), P(4) };
        var abw = new[]
        {
            Abw(1, D(2027, 3, 1), D(2027, 3, 31), AbwesenheitsTyp.FreiWunsch),
            Abw(2, D(2027, 3, 1), D(2027, 3, 31), AbwesenheitsTyp.Elternzeit),
            Abw(3, D(2027, 3, 1), D(2027, 3, 10), AbwesenheitsTyp.FZA),
            Abw(3, D(2027, 3, 11), D(2027, 3, 15), AbwesenheitsTyp.Fortbildung),
        };
        var ctx = PlanungsKontext.Erstelle(team, abw);
        Assert.Equal(31, SaldoRechner.VerfuegbareTage(ctx, team[0], 2027, 3));
        Assert.Equal(0, SaldoRechner.VerfuegbareTage(ctx, team[1], 2027, 3));
        Assert.Equal(0m, SaldoRechner.Soll(ctx, team[1], 2027, 3));
        Assert.Equal(0, SaldoRechner.Monatsmaximum(ctx, team[1], 2027, 3));
        Assert.Equal(16, SaldoRechner.VerfuegbareTage(ctx, team[2], 2027, 3));

        // Elternzeit, FZA und Fortbildung sperren die Person (harte Regel), Frei-Wunsch nicht.
        Assert.Contains(HarteRegeln.PruefePerson(ctx, team[1], new(D(2027, 3, 5), Diensttyp.Gyn)), v => v.Code == RegelCode.Abwesenheit);
        Assert.Contains(HarteRegeln.PruefePerson(ctx, team[2], new(D(2027, 3, 5), Diensttyp.Gyn)), v => v.Code == RegelCode.Abwesenheit);
        Assert.Empty(HarteRegeln.PruefePerson(ctx, team[2], new(D(2027, 3, 20), Diensttyp.Gyn)));
        Assert.DoesNotContain(HarteRegeln.PruefePerson(ctx, team[0], new(D(2027, 3, 5), Diensttyp.Gyn)), v => v.Schwere == RegelSchwere.Hart);
    }

    [Fact]
    public void NeueMitarbeitendeHabenSollErstAbEintrittUndWerdenVorherNichtEingeplant()
    {
        var neu = P(99);
        neu.Eintrittsdatum = D(2027, 3, 16);
        var team = Team(16).Append(neu).ToList();
        var ctx = PlanungsKontext.Erstelle(team);
        Assert.Equal(16, SaldoRechner.VerfuegbareTage(ctx, neu, 2027, 3));
        Assert.Equal(0, SaldoRechner.VerfuegbareTage(ctx, neu, 2027, 2));
        Assert.Contains(HarteRegeln.PruefePerson(ctx, neu, new(D(2027, 3, 10), Diensttyp.Gyn)), v => v.Code == RegelCode.Beschaeftigung);

        var e = Eingabe(2027, 3, team);
        var r = Plane(e);
        Assert.DoesNotContain(r.Dienste, d => d.PersonId == 99 && d.Datum < D(2027, 3, 16));
        Assert.Contains(r.Dienste, d => d.PersonId == 99);
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
    }

    [Fact]
    public void NiedrigsterSaldoWirdBevorzugt_VergleichbarerSaldoNachWochenendbelastung()
    {
        var samstag = new DienstSlot(D(2027, 3, 13), Diensttyp.Gyn);

        var deutlich = PlanungsKontext.Erstelle([P(1), P(2)]).MitSaldoVortrag(new Dictionary<int, SaldoStand> { [1] = new(10m, 8), [2] = new(10m, 10) });
        Assert.Equal(1, KandidatenSuche.Finde(deutlich, samstag, new SeededRandomProvider(1)).Kandidaten[0].Person.Id);

        // Saldo vergleichbar (gleiche 0,5-Stufe): P1 hat mehr Wochenendpunkte im Jahr → P2.
        var vergleichbar = PlanungsKontext.Erstelle([P(1), P(2)], dienste: [new(D(2027, 1, 9), Diensttyp.Gyn, 1)])
            .MitSaldoVortrag(new Dictionary<int, SaldoStand> { [1] = new(9.3m, 9), [2] = new(9.1m, 9) });
        for (var seed = 0; seed < 10; seed++)
            Assert.Equal(2, KandidatenSuche.Finde(vergleichbar, samstag, new SeededRandomProvider(seed)).Kandidaten[0].Person.Id);
    }

    [Fact]
    public void ZuerstBisZumMonatsmaximumDannNachSaldo()
    {
        // P1 hat einen sehr negativen Saldo, aber sein Maximum erreicht; P2 ist noch unter dem Maximum → P2.
        var dienste = new[] { 1, 4, 7, 22 }.Select(t => new DienstEintrag(D(2027, 3, t), Diensttyp.Gyn, 1));
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: dienste)
            .MitSaldoVortrag(new Dictionary<int, SaldoStand> { [1] = new(20m, 10), [2] = new(5m, 10) });
        Assert.Equal(2, KandidatenSuche.Finde(ctx, new(D(2027, 3, 15), Diensttyp.Gyn), new SeededRandomProvider(1)).Kandidaten[0].Person.Id);
    }

    [Fact]
    public void SaldenGleichenSichUeberMehrereMonateAusUndWerdenUebertragen()
    {
        var team = Enumerable.Range(1, 12).Select(i => P(i, pensum: i % 3 == 0 ? 50 : 100)).ToList();
        var historie = new List<DienstEintrag>();
        for (var monat = 10; monat <= 15; monat++)
        {
            var (j, m) = (2026 + (monat - 1) / 12, (monat - 1) % 12 + 1);
            var e = Eingabe(j, m, team, bestehende: historie.ToList(), seed: monat);
            var r = Plane(e);
            Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
            historie.AddRange(r.AlsEintraege().Where(d => d.PersonId.HasValue));
        }

        // Saldo über den Jahreswechsel (Okt 2026 – Mär 2027) ohne Rücksetzung.
        var ctx = PlanungsKontext.Erstelle(team, dienste: historie);
        var salden = SaldoRechner.VortragAusHistorie(ctx, 2027, 4);
        Assert.Equal(0m, Math.Round(salden.Values.Sum(s => s.Saldo), 10));
        var relativ = team.Select(p => SaldoRechner.RelativerSaldoAnzeige(salden[p.Id].Saldo, p.PensumProzent)).ToList();
        Assert.True(relativ.Max() - relativ.Min() <= 2.5m, string.Join(", ", relativ.Select(v => v.ToString("0.00"))));
    }

    [Fact]
    public void SainteLaguePriorisiertRelativZumPensum()
    {
        // Gleiches absolutes Defizit (−1): relativ liegt die 50-%-Kraft weiter zurück und wird bevorzugt.
        var team = Enumerable.Range(1, 10).Select(i => P(i)).Append(P(11, pensum: 50)).ToList();
        var ctx = PlanungsKontext.Erstelle(team).MitSaldoVortrag(new Dictionary<int, SaldoStand>
        {
            [1] = new(40m, 39),
            [11] = new(20m, 19),
        });
        var k = KandidatenSuche.Finde(ctx, new(D(2027, 3, 10), Diensttyp.Gyn), new SeededRandomProvider(1)).Kandidaten.ToList();
        Assert.True(k.FindIndex(x => x.Person.Id == 11) < k.FindIndex(x => x.Person.Id == 1));
        Assert.True(SaldoRechner.Prioritaet(new SaldoStand(20m, 19)) < SaldoRechner.Prioritaet(new SaldoStand(40m, 39)));
    }

    [Fact]
    public void TeilzeitUndVollzeitBleibenRelativAusgeglichen()
    {
        var team = Enumerable.Range(1, 16).Select(i => P(i, pensum: (i % 4) switch { 0 => 50, 1 => 80, _ => 100 })).ToList();
        var historie = new List<DienstEintrag>();
        for (var m = 1; m <= 12; m++)
        {
            var r = Plane(Eingabe(2027, m, team, bestehende: historie.ToList(), seed: m));
            historie.AddRange(r.AlsEintraege().Where(d => d.PersonId.HasValue));
        }

        var ctx = PlanungsKontext.Erstelle(team, dienste: historie);
        var stand = SaldoRechner.VortragAusHistorie(ctx, 2028, 1);
        var relativ = team.Select(p => SaldoRechner.RelativerSaldoAnzeige(stand[p.Id].Saldo, p.PensumProzent)).ToList();
        // Die 2+2-Typverteilung der Solldienste hat Vorrang vor dem Saldo; eine 50-%-Kraft kann daher
        // nach einem Jahr einen Dienst (= 2 Vollzeit-Dienste relativ) zurückliegen.
        Assert.True(relativ.Max() - relativ.Min() <= 2.5m, string.Join(", ", relativ.Select(v => v.ToString("0.00"))));
    }
}

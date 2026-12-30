using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class WochenendeTests
{
    // 08.01.2027 = Freitag
    private static readonly DateOnly Fr = D(2027, 1, 8), Sa = D(2027, 1, 9), So = D(2027, 1, 10);

    [Fact]
    public void Testdaten_Wochentage()
    {
        Assert.Equal(DayOfWeek.Friday, Fr.DayOfWeek);
        Assert.Equal(DayOfWeek.Saturday, Sa.DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, So.DayOfWeek);
    }

    [Fact] public void T21_FreitagZaehltHalbenPunkt() => Assert.Equal(0.5m, WochenendRegel.Punkte(Fr));
    [Fact] public void T22_SamstagZaehltEinenPunkt() => Assert.Equal(1.0m, WochenendRegel.Punkte(Sa));
    [Fact] public void T23_SonntagZaehltHalbenPunkt() => Assert.Equal(0.5m, WochenendRegel.Punkte(So));
    [Fact] public void T24_FreitagUndSonntagErgebenEinenPunkt() => Assert.Equal(1.0m, WochenendRegel.Punkte([Fr, So]));

    [Fact]
    public void T25_KomplettesWochenendeErgibtZweiPunkte()
    {
        Assert.Equal(2.0m, WochenendRegel.Punkte([Fr, Sa, So]));
        Assert.Equal(1.5m, WochenendRegel.Punkte([Fr, Sa]));
        Assert.Equal(1.5m, WochenendRegel.Punkte([Sa, So]));
        Assert.Equal(0m, WochenendRegel.Punkte(D(2027, 1, 11)));
    }

    [Fact]
    public void T26_WochenendkontingentBeiVierDienstenMaximalDreiPunkte()
    {
        Assert.Equal(3.0m, WochenendRegel.KontingentPunkte);
        // Januar 2027: Wochenenden 1–3, 15–17, 29–31.
        var bisher = new[] { 1, 3, 15, 17, 29 }.Select(t => new DienstEintrag(D(2027, 1, t), Diensttyp.Gyn, 1)).ToList();
        var ctx = PlanungsKontext.Erstelle([P(1)], dienste: bisher);
        Assert.Equal(2.5m, Belastung.WochenendPunkteImMonat(ctx, 1, 2027, 1));
        Assert.DoesNotContain(WeicheRegeln.Pruefe(ctx, ctx.Person(1)!, new(D(2027, 1, 31), Diensttyp.Gyn)), v => v.Code == RegelCode.Wochenendkontingent);

        ctx.Setze(new(D(2027, 1, 31), Diensttyp.Gyn), 1);
        Assert.Equal(3.0m, Belastung.WochenendPunkteImMonat(ctx, 1, 2027, 1));
        Assert.Contains(WeicheRegeln.Pruefe(ctx, ctx.Person(1)!, new(D(2027, 1, 30), Diensttyp.Geburtshilfe)), v => v.Code == RegelCode.Wochenendkontingent);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(80)]
    [InlineData(50)]
    [InlineData(25)]
    public void T27_WochenendkontingentIstUnabhaengigVomPensum(int pensum)
    {
        Assert.Equal(3.0m, WochenendRegel.Kontingent(pensum));
        var bisher = new[] { 1, 3, 15, 17 }.Select(t => new DienstEintrag(D(2027, 1, t), Diensttyp.Gyn, 1));
        var ctx = PlanungsKontext.Erstelle([P(1, pensum)], dienste: bisher);
        var samstag = KandidatenBewertung.Erstelle(ctx, ctx.Person(1)!, new(D(2027, 1, 30), Diensttyp.Gyn), new SeededRandomProvider(1));
        Assert.False(samstag.KontingentUeberschritten);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void T28_EinEinzigerWochenenddienstSperrtDasFolgendeWochenende(int tagImJanuar)
    {
        var ctx = PlanungsKontext.Erstelle([P(1)], dienste: [new(D(2027, 1, tagImJanuar), Diensttyp.Gyn, 1)]);
        Assert.True(HarteRegeln.VerletztFolgewochenende(ctx, 1, D(2027, 1, 16)));
        Assert.False(HarteRegeln.VerletztFolgewochenende(ctx, 1, D(2027, 1, 23)));
        Assert.False(HarteRegeln.VerletztFolgewochenende(ctx, 1, D(2027, 1, 13)));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    public void T29_FreitagSamstagUndSonntagDesFolgewochenendesSindGesperrt(int tagImJanuar)
    {
        var ctx = PlanungsKontext.Erstelle([P(1)], dienste: [new(So, Diensttyp.Geburtshilfe, 1)]);
        var v = HarteRegeln.PruefePerson(ctx, ctx.Person(1)!, new(D(2027, 1, tagImJanuar), Diensttyp.Gyn));
        Assert.Contains(v, x => x.Code == RegelCode.Folgewochenende);
    }

    [Fact]
    public void T30_FolgewochenendregelFunktioniertUeberMonatsgrenzenHinweg()
    {
        // Sonntag 31.01.2027 sperrt 05.–07.02.2027.
        var bestehend = new[] { new DienstEintrag(D(2027, 1, 31), Diensttyp.Gyn, 1) };
        var e = Eingabe(2027, 2, Team(20), bestehende: bestehend, abw: [Abw(2, D(2027, 2, 1), D(2027, 2, 28), AbwesenheitsTyp.Dienstwunsch)]);
        var r = Plane(e);
        Assert.DoesNotContain(r.Dienste, d => d.PersonId == 1 && d.Datum >= D(2027, 2, 5) && d.Datum <= D(2027, 2, 7));
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));

        // Jahreswechsel: Sonntag 27.12.2026 sperrt 01.–03.01.2027.
        var ctx = PlanungsKontext.Erstelle([P(1)], dienste: [new(D(2026, 12, 27), Diensttyp.Gyn, 1)]);
        Assert.True(HarteRegeln.VerletztFolgewochenende(ctx, 1, D(2027, 1, 1)));

        // Auch rückwärts: bereits geplantes Folgemonats-Wochenende sperrt das letzte Wochenende des Monats.
        var rueck = PlanungsKontext.Erstelle([P(1)], dienste: [new(D(2027, 2, 6), Diensttyp.Gyn, 1)]);
        Assert.True(HarteRegeln.VerletztFolgewochenende(rueck, 1, D(2027, 1, 30)));
    }

    [Fact]
    public void T31_UeberbesetzungUmgehtKeineHartenWochenendregeln()
    {
        foreach (var seed in new[] { 1, 2, 3, 4, 5 })
        {
            var e = Eingabe(2027, 1, Team(5), seed: seed);
            var r = Plane(e);
            Assert.Contains(r.Dienste, d => d.Ueberbesetzt);
            Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
        }
    }

    [Fact]
    public void T32_WochenendfairnessBeruecksichtigtDieBisherigeBelastung()
    {
        var historie = new[] { 9, 23 }.Select(t => new DienstEintrag(D(2027, 1, t), Diensttyp.Gyn, 1)).ToList();
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: historie);
        var samstag = new DienstSlot(D(2027, 3, 13), Diensttyp.Gyn);
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(2, KandidatenSuche.Finde(ctx, samstag, new SeededRandomProvider(seed)).Kandidaten[0].Person.Id);

        var r = Plane(Eingabe(2027, 3, Team(20)));
        var punkte = r.Dienste.Where(d => d.PersonId.HasValue).GroupBy(d => d.PersonId)
            .Select(g => WochenendRegel.Punkte(g.Select(d => d.Datum))).ToList();
        // §26.8: Der Saldo führt, Wochenendbelastung entscheidet bei vergleichbarem Saldo.
        // Innerhalb eines Monats höchstens ein volles Wochenende (2 Punkte) Unterschied, Kontingent stets eingehalten.
        Assert.True(punkte.Max() - punkte.Min() <= 2.0m, $"Wochenendpunkte zu ungleich: {string.Join(",", punkte)}");
        Assert.All(punkte, x => Assert.True(x <= WochenendRegel.KontingentPunkte));
    }
}

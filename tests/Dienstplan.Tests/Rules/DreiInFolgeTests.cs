using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Replacement;
using Dienstplan.Planning.Rules;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Rules;

/// <summary>§30 Keine drei Dienste in Folge im 2-Tage-Takt (weich).</summary>
public class DreiInFolgeTests
{
    // März 2027: 1. = Montag
    private static PlanungsKontext Mit(params int[] tage) =>
        PlanungsKontext.Erstelle([P(1), P(2)], dienste: tage.Select(t => new DienstEintrag(D(2027, 3, t), Diensttyp.Gyn, 1)).ToList());

    [Theory]
    [InlineData(new[] { 1, 3 }, 5, true)]   // Mo–Mi–Fr
    [InlineData(new[] { 1, 5 }, 3, true)]   // Lücke in der Mitte
    [InlineData(new[] { 7, 9 }, 5, true)]   // davor
    [InlineData(new[] { 1, 4 }, 6, false)]  // 3 Tage Abstand
    [InlineData(new[] { 1 }, 3, false)]     // nur zwei Dienste
    public void ErkenntDreierfolge(int[] bisher, int neu, bool verletzt) =>
        Assert.Equal(verletzt, DreiInFolge.Verletzt(Mit(bisher), 1, D(2027, 3, neu)));

    [Fact]
    public void WirdVermiedenSolangeAlternativenExistieren()
    {
        var k = KandidatenSuche.Finde(Mit(1, 3), new(D(2027, 3, 5), Diensttyp.Gyn), new SeededRandomProvider(1)).Kandidaten;
        Assert.Equal(2, k[0].Person.Id);
        Assert.True(k.Single(x => x.Person.Id == 1).DreiInFolge);

        // Weich: ohne Alternative wird die Person trotzdem eingesetzt.
        var allein = PlanungsKontext.Erstelle([P(1)], dienste: [new(D(2027, 3, 1), Diensttyp.Gyn, 1), new(D(2027, 3, 3), Diensttyp.Gyn, 1)]);
        Assert.Single(KandidatenSuche.Finde(allein, new(D(2027, 3, 5), Diensttyp.Gyn), new SeededRandomProvider(1)).Kandidaten);
    }

    [Fact]
    public void ManuelleAenderungErzeugtWarnung()
    {
        var v = AenderungsValidator.Validiere(Mit(1, 3), new(D(2027, 3, 5), Diensttyp.Gyn), 1);
        Assert.False(v.IstBlockiert);
        Assert.Contains(v.Warnungen, w => w.Code == RegelCode.DreiInFolge);
    }

    [Fact]
    public void FreitagSonntagBlockNurOhneDreierfolge()
    {
        // Wer Mittwoch Dienst hatte, würde mit Fr+So eine Dreierfolge bilden → kein Block.
        var ctx = PlanungsKontext.Erstelle(Team(4), dienste: [new(D(2027, 3, 3), Diensttyp.Gyn, 1)]);
        Assert.False(FreitagSonntag.SonntagMoeglich(ctx, ctx.Person(1)!, D(2027, 3, 5)));
        Assert.True(FreitagSonntag.SonntagMoeglich(ctx, ctx.Person(2)!, D(2027, 3, 5)));
    }

    [Fact]
    public void MonatsplanEnthaeltKeineDreierfolgenBeiAusreichendemTeam()
    {
        var team = Team(20);
        var historie = new List<DienstEintrag>();
        for (var m = 1; m <= 6; m++)
        {
            var r = Plane(Eingabe(2027, m, team, bestehende: historie.ToList(), seed: m));
            historie.AddRange(r.AlsEintraege().Where(d => d.PersonId.HasValue));
            Assert.DoesNotContain(r.Hinweise, h => h.Contains("2-Tage-Takt"));
        }

        foreach (var g in historie.GroupBy(d => d.PersonId!.Value))
        {
            var tage = g.Select(d => d.Datum).ToHashSet();
            Assert.DoesNotContain(tage, t => tage.Contains(t.AddDays(2)) && tage.Contains(t.AddDays(4)));
        }
    }
}

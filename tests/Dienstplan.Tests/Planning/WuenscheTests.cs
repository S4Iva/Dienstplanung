using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class WuenscheTests
{
    [Fact]
    public void T09_FreiWunschWirdRespektiertSolangeAlternativenExistieren()
    {
        var abw = new[] { Abw(4, D(2027, 3, 1), D(2027, 3, 31), AbwesenheitsTyp.FreiWunsch) };
        var r = Plane(Eingabe(2027, 3, Team(20), abw));
        Assert.DoesNotContain(r.Dienste, d => d.PersonId == 4);
    }

    [Fact]
    public void T10_FreiWunschWirdNurBeiFehlendenAlternativenUebergangen()
    {
        var tag = D(2027, 3, 10);
        var slot = new DienstSlot(tag, Diensttyp.Gyn);

        var mitAlternative = PlanungsKontext.Erstelle([P(1), P(2)], [Abw(1, tag, AbwesenheitsTyp.FreiWunsch)]);
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(2, KandidatenSuche.Finde(mitAlternative, slot, new SeededRandomProvider(seed)).Kandidaten[0].Person.Id);

        var ohneAlternative = PlanungsKontext.Erstelle([P(1), P(2)],
            [Abw(1, tag, AbwesenheitsTyp.FreiWunsch), Abw(2, tag, AbwesenheitsTyp.Urlaub)]);
        var k = Assert.Single(KandidatenSuche.Finde(ohneAlternative, slot, new SeededRandomProvider(1)).Kandidaten);
        Assert.Equal(1, k.Person.Id);
        Assert.True(k.FreiWunsch);

        // Frei-Wunsch wiegt schwerer als Überbesetzung einer anderen Person (Alternative existiert).
        var maxErreicht = PlanungsKontext.Erstelle([P(1), P(2, pensum: 25)], [Abw(1, tag, AbwesenheitsTyp.FreiWunsch)],
            dienste: [new(D(2027, 3, 1), Diensttyp.Gyn, 2)]);
        Assert.Equal(2, KandidatenSuche.Finde(maxErreicht, slot, new SeededRandomProvider(1)).Kandidaten[0].Person.Id);
    }

    [Fact]
    public void T11_DienstwunschWirdBevorzugt()
    {
        var tag = D(2027, 3, 10);
        var ctx = PlanungsKontext.Erstelle(Team(6), [Abw(5, tag, AbwesenheitsTyp.Dienstwunsch)]);
        for (var seed = 0; seed < 20; seed++)
            Assert.Equal(5, KandidatenSuche.Finde(ctx, new DienstSlot(tag, Diensttyp.Gyn), new SeededRandomProvider(seed)).Kandidaten[0].Person.Id);

        var r = Plane(Eingabe(2027, 3, Team(20), [Abw(17, D(2027, 3, 1), AbwesenheitsTyp.Dienstwunsch)]));
        Assert.Contains(r.Dienste, d => d.Datum == D(2027, 3, 1) && d.PersonId == 17);
    }
}

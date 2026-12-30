using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Rules;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class GrundregelnTests
{
    private static readonly PlanungsEingabe Standard = Eingabe(2027, 3, Team(20));

    [Fact]
    public void T01_GenauZweiDiensteProKalendertag()
    {
        var r = Plane(Standard);
        Assert.Equal(31, r.Dienste.Select(d => d.Datum).Distinct().Count());
        Assert.All(r.Dienste.GroupBy(d => d.Datum), g => Assert.Equal(2, g.Count()));
    }

    [Fact]
    public void T02_GenauEinGynDienstProTag()
    {
        var r = Plane(Standard);
        Assert.All(r.Dienste.GroupBy(d => d.Datum), g => Assert.Single(g, d => d.Typ == Diensttyp.Gyn));
    }

    [Fact]
    public void T03_GenauEinGeburtshilfeDienstProTag()
    {
        var r = Plane(Standard);
        Assert.All(r.Dienste.GroupBy(d => d.Datum), g => Assert.Single(g, d => d.Typ == Diensttyp.Geburtshilfe));
    }

    [Fact]
    public void T04_KeineDoppeltePersonAmSelbenTag()
    {
        var r = Plane(Standard);
        Assert.All(r.Dienste.GroupBy(d => d.Datum), g =>
        {
            var personen = g.Where(d => d.PersonId.HasValue).Select(d => d.PersonId).ToList();
            Assert.Equal(personen.Count, personen.Distinct().Count());
        });

        var ctx = PlanungsKontext.Erstelle([P(1)], dienste: [new(D(2027, 3, 1), Diensttyp.Gyn, 1)]);
        var v = HarteRegeln.PruefePerson(ctx, ctx.Person(1)!, new DienstSlot(D(2027, 3, 1), Diensttyp.Geburtshilfe));
        Assert.Contains(v, x => x.Code == RegelCode.DoppelterDienstAmTag);
    }

    [Fact]
    public void T05_Qualifikationspruefung()
    {
        var team = Team(10).Concat(Enumerable.Range(11, 10).Select(i => P(i, gh: false))).ToList();
        var r = Plane(Eingabe(2027, 3, team));
        var nurGyn = team.Where(p => !p.KannGeburtshilfe).Select(p => p.Id).ToHashSet();
        Assert.DoesNotContain(r.Dienste, d => d.Typ == Diensttyp.Geburtshilfe && d.PersonId is { } id && nurGyn.Contains(id));

        var ctx = PlanungsKontext.Erstelle([P(1, gh: false)]);
        Assert.Contains(HarteRegeln.PruefePerson(ctx, ctx.Person(1)!, new(D(2027, 3, 1), Diensttyp.Geburtshilfe)),
            v => v.Code == RegelCode.Qualifikation && v.Schwere == RegelSchwere.Hart);
    }

    [Theory]
    [InlineData(AbwesenheitsTyp.Urlaub, RegelCode.Urlaub)]
    public void T06_UrlaubSperrtPerson(AbwesenheitsTyp typ, RegelCode code) => AbwesenheitSperrt(typ, code);

    [Theory]
    [InlineData(AbwesenheitsTyp.Ausfall, RegelCode.Ausfall)]
    public void T07_AusfallSperrtPerson(AbwesenheitsTyp typ, RegelCode code) => AbwesenheitSperrt(typ, code);

    private static void AbwesenheitSperrt(AbwesenheitsTyp typ, RegelCode code)
    {
        var abw = new[] { Abw(3, D(2027, 3, 1), D(2027, 3, 31), typ), Abw(5, D(2027, 3, 10), D(2027, 3, 20), typ) };
        var r = Plane(Eingabe(2027, 3, Team(20), abw));
        Assert.DoesNotContain(r.Dienste, d => d.PersonId == 3);
        Assert.DoesNotContain(r.Dienste, d => d.PersonId == 5 && d.Datum.Day is >= 10 and <= 20);

        var ctx = PlanungsKontext.Erstelle([P(1)], [Abw(1, D(2027, 3, 1), typ)]);
        Assert.Contains(HarteRegeln.PruefePerson(ctx, ctx.Person(1)!, new(D(2027, 3, 1), Diensttyp.Gyn)),
            v => v.Code == code && v.Schwere == RegelSchwere.Hart);
    }

    [Fact]
    public void T08_MindestensEinDienstfreierTagZwischenZweiDiensten()
    {
        var r = Plane(Standard);
        foreach (var g in r.Dienste.Where(d => d.PersonId.HasValue).GroupBy(d => d.PersonId))
        {
            var tage = g.Select(d => d.Datum.DayNumber).OrderBy(x => x).ToList();
            Assert.All(tage.Zip(tage.Skip(1)), t => Assert.True(t.Second - t.First >= 2));
        }

        var ctx = PlanungsKontext.Erstelle([P(1)], dienste: [new(D(2027, 3, 1), Diensttyp.Gyn, 1)]);
        Assert.Contains(HarteRegeln.PruefePerson(ctx, ctx.Person(1)!, new(D(2027, 3, 2), Diensttyp.Gyn)), v => v.Code == RegelCode.Ruhetag);
        Assert.DoesNotContain(HarteRegeln.PruefePerson(ctx, ctx.Person(1)!, new(D(2027, 3, 3), Diensttyp.Gyn)), v => v.Code == RegelCode.Ruhetag);
    }
}

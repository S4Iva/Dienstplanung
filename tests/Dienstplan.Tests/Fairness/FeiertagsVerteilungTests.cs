using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Rules;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Fairness;

/// <summary>§28 Feiertagsverteilung zu Jahresbeginn.</summary>
public class FeiertagsVerteilungTests
{
    private static List<Holiday> Feiertage(int jahr) =>
    [
        new() { Datum = new DateOnly(jahr, 1, 1), Bezeichnung = "Neujahr" },
        new() { Datum = new DateOnly(jahr, 5, 1), Bezeichnung = "Tag der Arbeit" },
        new() { Datum = new DateOnly(jahr, 10, 3), Bezeichnung = "Tag der Deutschen Einheit" },
        new() { Datum = new DateOnly(jahr, 12, 25), Bezeichnung = "1. Weihnachtstag" },
        new() { Datum = new DateOnly(jahr, 12, 26), Bezeichnung = "2. Weihnachtstag" },
    ];

    private static FeiertagsEingabe Eingabe(int jahr, IReadOnlyCollection<Person> team, IReadOnlyCollection<DienstEintrag>? historie = null,
        IReadOnlyCollection<Absence>? abw = null, int seed = 1) =>
        new(jahr, seed, team, abw ?? [], [.. Feiertage(jahr - 1), .. Feiertage(jahr)], historie ?? []);

    [Fact]
    public void AlleFeiertagsdiensteWerdenRegelkonformZugeteilt()
    {
        var team = Team(12);
        var r = FeiertagsVerteiler.Verteile(Eingabe(2027, team));
        Assert.Equal(10, r.Count);
        Assert.All(r, v => Assert.NotNull(v.PersonId));

        // Weihnachten: 25. und 26. sind aufeinanderfolgende Tage → nie dieselbe Person.
        var w1 = r.Where(v => v.Datum.Day == 25).Select(v => v.PersonId).ToHashSet();
        var w2 = r.Where(v => v.Datum.Day == 26).Select(v => v.PersonId).ToHashSet();
        Assert.Empty(w1.Intersect(w2));
        Assert.All(r.GroupBy(v => v.Datum), g => Assert.Equal(2, g.Select(v => v.PersonId).Distinct().Count()));
    }

    [Fact]
    public void LetzteJahreWerdenBeruecksichtigt()
    {
        var team = Team(6);
        // P1–P4 hatten 2026 alle Feiertage → 2027 kommen zuerst P5 und P6 dran.
        var historie = Feiertage(2026).SelectMany((f, i) => new[]
        {
            new DienstEintrag(f.Datum, Diensttyp.Gyn, 1 + i % 2),
            new DienstEintrag(f.Datum, Diensttyp.Geburtshilfe, 3 + i % 2),
        }).ToList();
        var r = FeiertagsVerteiler.Verteile(Eingabe(2027, team, historie));
        var neujahr = r.Where(v => v.Datum == D(2027, 1, 1)).Select(v => v.PersonId!.Value).ToHashSet();
        Assert.True(neujahr.SetEquals([5, 6]));

        // Über das Jahr verteilt: P5/P6 dürfen nicht mehr Feiertage bekommen als die anderen zusammen ausgleichen müssen.
        var anzahl = r.GroupBy(v => v.PersonId!.Value).ToDictionary(g => g.Key, g => g.Count());
        Assert.True(anzahl.GetValueOrDefault(5) >= anzahl.GetValueOrDefault(1));
    }

    [Fact]
    public void P31_FeiertagsRueckblickUmfasstNurZweiJahre()
    {
        var team = Team(4);
        // P1/P2 hatten 2024 alle Feiertage (vor 3 Jahren → zählt seit §31.3 nicht mehr), P3/P4 einen Feiertag 2026.
        var historie = Feiertage(2024).SelectMany(f => new[] { new DienstEintrag(f.Datum, Diensttyp.Gyn, 1), new DienstEintrag(f.Datum, Diensttyp.Geburtshilfe, 2) })
            .Append(new DienstEintrag(D(2026, 5, 1), Diensttyp.Gyn, 3))
            .Append(new DienstEintrag(D(2026, 5, 1), Diensttyp.Geburtshilfe, 4))
            .ToList();
        var eingabe = new FeiertagsEingabe(2027, 1, team, [], [.. Feiertage(2024), .. Feiertage(2025), .. Feiertage(2026), .. Feiertage(2027)], historie);

        var neujahr = FeiertagsVerteiler.Verteile(eingabe).Where(v => v.Datum == D(2027, 1, 1)).Select(v => v.PersonId!.Value).ToHashSet();
        Assert.True(neujahr.SetEquals([1, 2]));
    }

    [Fact]
    public void GleicherFeiertagWieImVorjahrWirdVermieden()
    {
        var team = Team(4);
        var historie = new List<DienstEintrag> { new(D(2026, 12, 25), Diensttyp.Gyn, 1), new(D(2026, 12, 25), Diensttyp.Geburtshilfe, 2) };
        for (var seed = 0; seed < 10; seed++)
        {
            var r = FeiertagsVerteiler.Verteile(Eingabe(2027, team, historie, seed: seed));
            Assert.DoesNotContain(r, v => v.Datum == D(2027, 12, 25) && v.PersonId is 1 or 2);
        }
    }

    [Fact]
    public void TeilzeitWirdRelativZumPensumBelastet()
    {
        // Je ein Feiertagsdienst Vorjahr: 50-%-Kraft ist relativ doppelt belastet → nachrangig.
        var team = new[] { P(1), P(2, pensum: 50), P(3), P(4) };
        var historie = new List<DienstEintrag> { new(D(2026, 10, 3), Diensttyp.Gyn, 1), new(D(2026, 10, 3), Diensttyp.Geburtshilfe, 2) };
        var r = FeiertagsVerteiler.Verteile(Eingabe(2027, team, historie));
        var neujahr = r.Where(v => v.Datum == D(2027, 1, 1)).Select(v => v.PersonId!.Value).ToHashSet();
        Assert.True(neujahr.SetEquals([3, 4]));
        // 1. Mai: P1, P3, P4 haben je 1,0 – die 50-%-Kraft 2,0 (1 Dienst ÷ 0,5) und bleibt außen vor.
        var zweiterFeiertag = r.Where(v => v.Datum == D(2027, 5, 1)).Select(v => v.PersonId!.Value).ToHashSet();
        Assert.DoesNotContain(2, zweiterFeiertag);
    }

    [Fact]
    public void UrlaubUndBestehendeDiensteWerdenBeachtet()
    {
        var team = Team(4);
        var abw = new[] { Abw(1, D(2027, 1, 1), D(2027, 1, 6), AbwesenheitsTyp.Urlaub) };
        var historie = new List<DienstEintrag> { new(D(2026, 12, 31), Diensttyp.Gyn, 2) }; // Ruhetag zum 01.01.
        var r = FeiertagsVerteiler.Verteile(Eingabe(2027, team, historie, abw));
        Assert.DoesNotContain(r, v => v.Datum == D(2027, 1, 1) && v.PersonId is 1 or 2);
    }

    [Fact]
    public void UngueltigeVorgabenEntfallenMitHinweis()
    {
        var ctx = PlanungsKontext.Erstelle(Team(4), [Abw(1, D(2027, 5, 1), AbwesenheitsTyp.Urlaub)]);
        var (gueltig, hinweise) = FeiertagsVerteiler.PruefeVorgaben(ctx,
        [
            new(D(2027, 5, 1), Diensttyp.Gyn, 1),
            new(D(2027, 5, 1), Diensttyp.Geburtshilfe, 2),
        ]);
        var g = Assert.Single(gueltig);
        Assert.Equal(2, g.PersonId);
        Assert.Contains(hinweise, h => h.Contains("entfällt") && h.Contains("Urlaub"));
        Assert.Equal(2, ctx.PersonAm(D(2027, 5, 1), Diensttyp.Geburtshilfe));
        Assert.Empty(HarteRegeln.PruefePerson(ctx, ctx.Person(3)!, new(D(2027, 5, 1), Diensttyp.Gyn)));
    }
}

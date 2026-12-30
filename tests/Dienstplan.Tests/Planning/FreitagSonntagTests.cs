using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

/// <summary>§27 Wer freitags arbeitet, arbeitet möglichst auch sonntags (weiche Regel).</summary>
public class FreitagSonntagTests
{
    private static HashSet<int> PersonenAm(PlanungsErgebnis r, DateOnly tag) =>
        r.Dienste.Where(d => d.Datum == tag && d.PersonId.HasValue).Select(d => d.PersonId!.Value).ToHashSet();

    [Fact]
    public void FreitagspersonenUebernehmenAuchDenSonntag()
    {
        var e = Eingabe(2027, 3, Team(20));
        var r = Plane(e);
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));

        // März 2027: Freitage 5., 12., 19., 26.
        foreach (var fr in new[] { 5, 12, 19, 26 }.Select(t => D(2027, 3, t)))
        {
            var freitag = PersonenAm(r, fr);
            Assert.Equal(2, freitag.Count);
            Assert.True(freitag.SetEquals(PersonenAm(r, fr.AddDays(2))), $"{fr}: Freitag {string.Join(",", freitag)} / Sonntag {string.Join(",", PersonenAm(r, fr.AddDays(2)))}");
            Assert.Empty(freitag.Intersect(PersonenAm(r, fr.AddDays(1))));
        }
    }

    [Fact]
    public void DiensttypDarfZwischenFreitagUndSonntagWechseln()
    {
        // P1 nur Gyn, P2 nur Geburtshilfe – P3 kann beides und muss den Wechsel zulassen.
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: [new(D(2027, 3, 5), Diensttyp.Gyn, 1)]);
        var sonntagGh = new DienstSlot(D(2027, 3, 7), Diensttyp.Geburtshilfe);
        var k = KandidatenSuche.Finde(ctx, sonntagGh, new SeededRandomProvider(1)).Kandidaten.ToList();
        Assert.Equal(1, k[0].Person.Id);
        Assert.True(k[0].Gekoppelt);
    }

    [Fact]
    public void FreiWunschAmSonntagGiltNurFuerDenSonntag()
    {
        var fr = D(2027, 3, 5);
        var ctx = PlanungsKontext.Erstelle(Team(4), [Abw(1, fr.AddDays(2), AbwesenheitsTyp.FreiWunsch), Abw(2, fr, AbwesenheitsTyp.Dienstwunsch)]);
        var k = KandidatenSuche.Finde(ctx, new(fr, Diensttyp.Gyn), new SeededRandomProvider(1)).Kandidaten.ToList();

        // P1 bleibt am Freitag einsetzbar (kein Frei-Wunsch), aber ohne möglichen Block nachrangig.
        var p1 = k.Single(x => x.Person.Id == 1);
        Assert.False(p1.FreiWunsch);
        Assert.False(p1.BlockMoeglich);
        Assert.True(k.Where(x => x.Person.Id is 3 or 4).All(x => x.BlockMoeglich));
        Assert.True(k.FindIndex(x => x.Person.Id == 1) > k.FindIndex(x => x.Person.Id == 3));
    }

    [Fact]
    public void KopplungIstWeich_OhneMoeglichenSonntagWirdTrotzdemBesetzt()
    {
        // Alle haben am Sonntag Urlaub außer zwei Personen – Freitag und Sonntag werden einzeln besetzt.
        var team = Team(8);
        var abw = team.Skip(2).Select(p => Abw(p.Id, D(2027, 3, 7), AbwesenheitsTyp.Urlaub)).ToList();
        var e = Eingabe(2027, 3, team, abw);
        var r = Plane(e);
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
        Assert.DoesNotContain(r.Dienste, d => d.Datum == D(2027, 3, 5) && d.PersonId is null);
        Assert.Equal(2, PersonenAm(r, D(2027, 3, 7)).Count);
    }

    [Fact]
    public void KopplungFunktioniertUeberDenMonatswechsel()
    {
        // Freitag 30.04.2027, Sonntag 02.05.2027.
        var team = Team(20);
        var april = Plane(Eingabe(2027, 4, team, seed: 3));
        var freitag = PersonenAm(april, D(2027, 4, 30));
        var e = Eingabe(2027, 5, team, bestehende: april.AlsEintraege().Where(d => d.PersonId.HasValue).ToList(), seed: 3);
        var mai = Plane(e);
        Assert.True(freitag.SetEquals(PersonenAm(mai, D(2027, 5, 2))));
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, mai));
    }

    [Fact]
    public void FeiertagAufFreitagAendertDieKopplungNicht()
    {
        var karfreitag = new Dienstplan.Domain.Entities.Holiday { Datum = D(2027, 3, 26), Bezeichnung = "Karfreitag" };
        var r = Plane(Eingabe(2027, 3, Team(20), feiertage: [karfreitag]));
        Assert.True(PersonenAm(r, D(2027, 3, 26)).SetEquals(PersonenAm(r, D(2027, 3, 28))));
    }
}

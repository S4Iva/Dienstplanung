using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Replacement;
using Dienstplan.Planning.Rules;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Replacement;

public class ManuelleAenderungTests
{
    private static readonly DateOnly Tag = D(2027, 3, 10);

    public static TheoryData<string> HarteFaelle => ["Qualifikation", "Urlaub", "Ausfall", "Folgetag", "SelberTag", "ZweiUnerfahrene", "OhneErfahreneUnterstuetzung"];

    [Theory]
    [MemberData(nameof(HarteFaelle))]
    public void T37_HarteRegelverstoesseWerdenBlockiert(string fall)
    {
        var personen = new[] { P(1), P(2), P(3, gh: false), P(4, erfGyn: false, erfGh: false), P(5, erfGyn: false, erfGh: false) };
        var abw = new[] { Abw(1, Tag, AbwesenheitsTyp.Urlaub), Abw(2, Tag, AbwesenheitsTyp.Ausfall) };
        var gh = new DienstSlot(Tag, Diensttyp.Geburtshilfe);
        PlanungsKontext Ctx(params DienstEintrag[] d) => PlanungsKontext.Erstelle(personen, abw, dienste: d);

        var (ctx, person, code) = fall switch
        {
            "Qualifikation" => (Ctx(), 3, RegelCode.Qualifikation),
            "Urlaub" => (Ctx(), 1, RegelCode.Urlaub),
            "Ausfall" => (Ctx(), 2, RegelCode.Ausfall),
            "Folgetag" => (Ctx(new DienstEintrag(Tag.AddDays(1), Diensttyp.Gyn, 3)), 3, RegelCode.Ruhetag),
            "SelberTag" => (Ctx(new DienstEintrag(Tag, Diensttyp.Gyn, 5)), 5, RegelCode.DoppelterDienstAmTag),
            "ZweiUnerfahrene" => (Ctx(new DienstEintrag(Tag, Diensttyp.Gyn, 5)), 4, RegelCode.Erfahrung),
            _ => (Ctx(), 4, RegelCode.Erfahrung),
        };

        var slot = fall == "Folgetag" ? new DienstSlot(Tag, Diensttyp.Gyn) : gh;
        var ergebnis = AenderungsValidator.Validiere(ctx, slot, person);
        Assert.True(ergebnis.IstBlockiert);
        Assert.Contains(ergebnis.Harte, v => v.Code == code);
        Assert.False(ergebnis.Erlaubt(warnungenBestaetigt: true, wochenendAusnahmeBestaetigt: true));
    }

    [Fact]
    public void T38_WeicheRegelverstoesseErzeugenWarnungen()
    {
        // 4 Dienste im März (Maximum) und bereits ein Zusatzdienst im Januar (5 Dienste) – das Quartalskontingent ist verbraucht.
        var bisher = new[] { 1, 3, 5, 7 }.Select(t => new DienstEintrag(D(2027, 3, t), Diensttyp.Gyn, 1))
            .Concat(new[] { 1, 4, 7, 10, 13 }.Select(t => new DienstEintrag(D(2027, 1, t), Diensttyp.Gyn, 1)));
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], [Abw(1, D(2027, 3, 22), AbwesenheitsTyp.FreiWunsch)], dienste: bisher);
        var ergebnis = AenderungsValidator.Validiere(ctx, new(D(2027, 3, 22), Diensttyp.Gyn), 1);

        Assert.False(ergebnis.IstBlockiert);
        Assert.True(ergebnis.BenoetigtBestaetigung);
        Assert.Contains(ergebnis.Warnungen, v => v.Code == RegelCode.Monatsmaximum);
        Assert.Contains(ergebnis.Warnungen, v => v.Code == RegelCode.FreiWunsch);
        Assert.False(ergebnis.Erlaubt(warnungenBestaetigt: false, wochenendAusnahmeBestaetigt: false));
        Assert.True(ergebnis.Erlaubt(warnungenBestaetigt: true, wochenendAusnahmeBestaetigt: false));
    }

    [Fact]
    public void FolgewochenendeBenoetigtGesonderteBestaetigung()
    {
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: [new(D(2027, 3, 6), Diensttyp.Gyn, 1)]);
        var ergebnis = AenderungsValidator.Validiere(ctx, new(D(2027, 3, 13), Diensttyp.Gyn), 1);
        Assert.False(ergebnis.IstBlockiert);
        Assert.True(ergebnis.BenoetigtWochenendAusnahme);
        Assert.False(ergebnis.Erlaubt(warnungenBestaetigt: true, wochenendAusnahmeBestaetigt: false));
        Assert.True(ergebnis.Erlaubt(warnungenBestaetigt: true, wochenendAusnahmeBestaetigt: true));
    }

    [Fact]
    public void T40_ErsatzvorschlaegeBeruecksichtigenAlleHartenRegeln()
    {
        var team = Enumerable.Range(1, 14).Select(i => P(i, gh: i != 3, erfGyn: i % 2 != 0, erfGh: i % 2 != 0)).ToList();
        var abw = new[] { Abw(5, D(2027, 3, 1), D(2027, 3, 31), AbwesenheitsTyp.Urlaub) };
        var e = Eingabe(2027, 3, team, abw);
        var plan = Plane(e);
        var ctx = PlanungsKontext.Erstelle(team, abw, dienste: plan.AlsEintraege());

        foreach (var dienst in plan.Dienste.Where(d => d.PersonId.HasValue))
        {
            var slot = new DienstSlot(dienst.Datum, dienst.Typ);
            foreach (var v in ErsatzFinder.FindeErsatz(ctx, slot, new SeededRandomProvider(1)))
            {
                Assert.NotEqual(dienst.PersonId, v.Person.Id);
                var pruefung = AenderungsValidator.Validiere(ctx, slot, v.Person.Id);
                Assert.False(pruefung.IstBlockiert, string.Join("; ", pruefung.Harte));
                Assert.False(pruefung.BenoetigtWochenendAusnahme);
            }
        }
    }

    [Fact]
    public void TauschvorschlaegeSindRegelkonform()
    {
        var team = Team(16);
        var e = Eingabe(2027, 3, team);
        var plan = Plane(e);
        var ctx = PlanungsKontext.Erstelle(team, dienste: plan.AlsEintraege());
        var ziel = new DienstSlot(D(2027, 3, 15), Diensttyp.Gyn);
        var ausgefallen = ctx.PersonAm(ziel);

        var vorschlaege = ErsatzFinder.FindeTausch(ctx, ziel);
        Assert.NotEmpty(vorschlaege);
        foreach (var t in vorschlaege)
        {
            Assert.Equal(ausgefallen, t.PersonZiel);
            Assert.NotEqual(ziel.Datum, t.Gegenstueck.Datum);
            Assert.True(ErsatzFinder.PruefeTausch(ctx, ziel, t.Gegenstueck).Zulaessig);
        }
    }

    [Fact]
    public void TauschImSelbenMonatErzeugtKeineMonatsmaximumWarnung()
    {
        var dienste = new[] { 1, 3, 5, 7, 9 }.Select(t => new DienstEintrag(D(2027, 3, t), Diensttyp.Gyn, 1))
            .Append(new DienstEintrag(D(2027, 3, 20), Diensttyp.Gyn, 2));
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], dienste: dienste);
        var pruefung = ErsatzFinder.PruefeTausch(ctx, new(D(2027, 3, 9), Diensttyp.Gyn), new(D(2027, 3, 20), Diensttyp.Gyn));
        Assert.True(pruefung.Zulaessig);
        Assert.DoesNotContain(pruefung.Verstoesse, v => v.Code == RegelCode.Monatsmaximum);
    }
}

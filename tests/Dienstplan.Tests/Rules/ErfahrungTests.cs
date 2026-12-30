using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Replacement;
using Dienstplan.Planning.Rules;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Rules;

public class ErfahrungTests
{
    private static readonly DateOnly Tag = D(2027, 3, 10);

    [Fact]
    public void T17_ErfahreneGynPersonMitUnerfahrenerGeburtshilfePerson()
    {
        var gyn = P(1, erfGyn: true, erfGh: false);
        var gh = P(2, erfGyn: false, erfGh: false);
        Assert.True(HarteRegeln.ErfahrungZulaessig(gyn, gh));

        var ctx = PlanungsKontext.Erstelle([gyn, gh], dienste: [new(Tag, Diensttyp.Gyn, 1)]);
        Assert.DoesNotContain(AenderungsValidator.Validiere(ctx, new(Tag, Diensttyp.Geburtshilfe), 2).Verstoesse, v => v.Code == RegelCode.Erfahrung);
    }

    [Fact]
    public void T18_ErfahreneGeburtshilfePersonMitUnerfahrenerGynPerson()
    {
        var gyn = P(1, erfGyn: false, erfGh: false);
        var gh = P(2, erfGyn: false, erfGh: true);
        Assert.True(HarteRegeln.ErfahrungZulaessig(gyn, gh));

        var ctx = PlanungsKontext.Erstelle([gyn, gh], dienste: [new(Tag, Diensttyp.Geburtshilfe, 2)]);
        Assert.DoesNotContain(AenderungsValidator.Validiere(ctx, new(Tag, Diensttyp.Gyn), 1).Verstoesse, v => v.Code == RegelCode.Erfahrung);
    }

    [Fact]
    public void T19_ZweiUnerfahrenePersonenDuerfenNichtGemeinsamEingeteiltWerden()
    {
        var gyn = P(1, erfGyn: false, erfGh: false);
        var gh = P(2, erfGyn: false, erfGh: false);
        Assert.False(HarteRegeln.ErfahrungZulaessig(gyn, gh));
        Assert.False(HarteRegeln.ErfahrungZulaessig(gyn, null));

        var ctx = PlanungsKontext.Erstelle([gyn, gh], dienste: [new(Tag, Diensttyp.Gyn, 1)]);
        var ergebnis = AenderungsValidator.Validiere(ctx, new(Tag, Diensttyp.Geburtshilfe), 2);
        Assert.True(ergebnis.IstBlockiert);
        Assert.Contains(ergebnis.Harte, v => v.Code == RegelCode.Erfahrung);

        // Planung mit vielen Unerfahrenen: Regel wird nie verletzt, notfalls bleibt der Dienst OFFEN.
        var team = Enumerable.Range(1, 12).Select(i => P(i, erfGyn: i % 3 == 0, erfGh: i % 4 == 0)).ToList();
        var e = Eingabe(2027, 3, team);
        var r = Plane(e);
        Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
    }

    /// <summary>§31.2: Erfahrung je Fachbereich als Häkchen statt Dienstjahren (ersetzt die Jahresgrenze „ab 2 Jahren“).</summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void T20_ErfahrungJeFachbereichAlsHaekchen(bool gyn, bool gh)
    {
        var p = P(1, erfGyn: gyn, erfGh: gh);
        Assert.Equal(gyn, p.IstErfahren(Diensttyp.Gyn));
        Assert.Equal(gh, p.IstErfahren(Diensttyp.Geburtshilfe));

        // Paarung: Eine unerfahrene Person braucht eine im anderen Dienst erfahrene Person.
        var unerfahren = P(2, erfGyn: false, erfGh: false);
        Assert.Equal(gyn, HarteRegeln.ErfahrungZulaessig(p, unerfahren));
        Assert.Equal(gh, HarteRegeln.ErfahrungZulaessig(unerfahren, p));
    }
}

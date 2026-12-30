using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Fairness;

public class FeiertagTests
{
    private static readonly Holiday Ostermontag = new() { Id = 1, Datum = D(2027, 3, 29), Bezeichnung = "Ostermontag" };
    private static readonly Holiday Samstagsfeiertag = new() { Id = 2, Datum = D(2027, 5, 1), Bezeichnung = "Tag der Arbeit" };

    [Fact]
    public void T33_FeiertageWerdenErkannt()
    {
        var inaktiv = new Holiday { Id = 3, Datum = D(2027, 12, 24), Bezeichnung = "Heiligabend", Aktiv = false };
        var ctx = PlanungsKontext.Erstelle([P(1)], feiertage: [Ostermontag, inaktiv]);
        Assert.True(ctx.IstFeiertag(D(2027, 3, 29)));
        Assert.False(ctx.IstFeiertag(D(2027, 3, 30)));
        Assert.False(ctx.IstFeiertag(D(2027, 12, 24)));
    }

    [Fact]
    public void T34_FeiertagsbelastungWirdSeparatGezaehlt()
    {
        var dienste = new[] { new DienstEintrag(D(2027, 3, 29), Diensttyp.Gyn, 1), new DienstEintrag(D(2027, 3, 31), Diensttyp.Gyn, 1) };
        var s = Assert.Single(StatistikRechner.Berechne(2027, [P(1)], dienste, [Ostermontag]));
        Assert.Equal(1, s.Feiertage);
        Assert.Equal(0m, s.WochenendPunkte);
        Assert.Equal(2, s.Gesamt);

        // Feiertagsfairness in der Kandidatenwahl
        var ctx = PlanungsKontext.Erstelle([P(1), P(2)], feiertage: [Ostermontag, new Holiday { Datum = D(2027, 1, 6), Bezeichnung = "Dreikönig" }],
            dienste: [new(D(2027, 1, 6), Diensttyp.Gyn, 1)]);
        for (var seed = 0; seed < 10; seed++)
            Assert.Equal(2, KandidatenSuche.Finde(ctx, new(D(2027, 3, 29), Diensttyp.Gyn), new SeededRandomProvider(seed)).Kandidaten[0].Person.Id);
    }

    [Fact]
    public void T35_WochenendfeiertagWirdInBeidenFairnesskategorienBeruecksichtigt()
    {
        Assert.Equal(DayOfWeek.Saturday, Samstagsfeiertag.Datum.DayOfWeek);
        var s = Assert.Single(StatistikRechner.Berechne(2027, [P(1)], [new(Samstagsfeiertag.Datum, Diensttyp.Gyn, 1)], [Samstagsfeiertag]));
        Assert.Equal(1, s.Feiertage);
        Assert.Equal(1, s.Samstage);
        Assert.Equal(1.0m, s.WochenendPunkte);
    }

    [Fact]
    public void T36_DienstWirdInDerGesamtzahlNurEinmalGezaehlt()
    {
        var s = Assert.Single(StatistikRechner.Berechne(2027, [P(1)], [new(Samstagsfeiertag.Datum, Diensttyp.Geburtshilfe, 1)], [Samstagsfeiertag]));
        Assert.Equal(1, s.Gesamt);
        Assert.Equal(1, s.Geburtshilfe);
        Assert.Equal(1, s.ProMonat.Sum());
    }
}

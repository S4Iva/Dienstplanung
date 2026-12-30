using Dienstplan.Domain.Rules;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Fairness;

public class FeiertagsKalenderTests
{
    [Theory]
    [InlineData(2024, 3, 31)]
    [InlineData(2025, 4, 20)]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2028, 4, 16)]
    [InlineData(2038, 4, 25)]
    public void OstersonntagWirdKorrektBerechnet(int jahr, int monat, int tag) =>
        Assert.Equal(new DateOnly(jahr, monat, tag), FeiertagsKalender.Ostersonntag(jahr));

    [Fact]
    public void BadenWuerttemberg2027()
    {
        var f = FeiertagsKalender.BadenWuerttemberg(2027).ToDictionary(x => x.Bezeichnung, x => x.Datum);
        Assert.Equal(12, f.Count);
        Assert.Equal(D(2027, 1, 6), f["Heilige Drei Könige"]);
        Assert.Equal(D(2027, 3, 26), f["Karfreitag"]);
        Assert.Equal(D(2027, 3, 29), f["Ostermontag"]);
        Assert.Equal(D(2027, 5, 6), f["Christi Himmelfahrt"]);
        Assert.Equal(D(2027, 5, 17), f["Pfingstmontag"]);
        Assert.Equal(D(2027, 5, 27), f["Fronleichnam"]);
        Assert.Equal(D(2027, 11, 1), f["Allerheiligen"]);
        Assert.DoesNotContain("Reformationstag", f.Keys);
    }
}

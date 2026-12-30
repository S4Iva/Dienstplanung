namespace Dienstplan.Domain.Rules;

/// <summary>Gesetzliche Feiertage Baden-Württemberg (ohne Heiligabend/Silvester – diese sind keine gesetzlichen Feiertage).</summary>
public static class FeiertagsKalender
{
    /// <summary>Ostersonntag nach der Gaußschen Osterformel (gregorianisch, anonymer Algorithmus).</summary>
    public static DateOnly Ostersonntag(int jahr)
    {
        var a = jahr % 19;
        var b = jahr / 100;
        var c = jahr % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var monat = (h + l - 7 * m + 114) / 31;
        var tag = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(jahr, monat, tag);
    }

    public static IReadOnlyList<(DateOnly Datum, string Bezeichnung)> BadenWuerttemberg(int jahr)
    {
        var ostern = Ostersonntag(jahr);
        return
        [
            (new DateOnly(jahr, 1, 1), "Neujahr"),
            (new DateOnly(jahr, 1, 6), "Heilige Drei Könige"),
            (ostern.AddDays(-2), "Karfreitag"),
            (ostern.AddDays(1), "Ostermontag"),
            (new DateOnly(jahr, 5, 1), "Tag der Arbeit"),
            (ostern.AddDays(39), "Christi Himmelfahrt"),
            (ostern.AddDays(50), "Pfingstmontag"),
            (ostern.AddDays(60), "Fronleichnam"),
            (new DateOnly(jahr, 10, 3), "Tag der Deutschen Einheit"),
            (new DateOnly(jahr, 11, 1), "Allerheiligen"),
            (new DateOnly(jahr, 12, 25), "1. Weihnachtstag"),
            (new DateOnly(jahr, 12, 26), "2. Weihnachtstag"),
        ];
    }
}

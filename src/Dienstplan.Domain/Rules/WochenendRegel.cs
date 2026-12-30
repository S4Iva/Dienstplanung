using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Rules;

/// <summary>§10: Wochenende = Freitag bis Sonntag, Punkte Fr 0,5 / Sa 1,0 / So 0,5.</summary>
public static class WochenendRegel
{
    public const decimal PunkteFreitag = 0.5m;
    public const decimal PunkteSamstag = 1.0m;
    public const decimal PunkteSonntag = 0.5m;

    /// <summary>§10.2: 3 Punkte bei vier Diensten, unabhängig vom Pensum.</summary>
    public const decimal KontingentPunkte = 3.0m;

    public static Wochenendtag Tag(DateOnly datum) => datum.DayOfWeek switch
    {
        DayOfWeek.Friday => Wochenendtag.Freitag,
        DayOfWeek.Saturday => Wochenendtag.Samstag,
        DayOfWeek.Sunday => Wochenendtag.Sonntag,
        _ => Wochenendtag.Keiner,
    };

    public static bool IstWochenende(DateOnly datum) => Tag(datum) != Wochenendtag.Keiner;

    public static decimal Punkte(DateOnly datum) => Tag(datum) switch
    {
        Wochenendtag.Freitag => PunkteFreitag,
        Wochenendtag.Samstag => PunkteSamstag,
        Wochenendtag.Sonntag => PunkteSonntag,
        _ => 0m,
    };

    public static decimal Punkte(IEnumerable<DateOnly> daten) => daten.Distinct().Sum(Punkte);

    /// <summary>Freitag des Wochenendes, zu dem das Datum gehört; null an Werktagen Mo–Do.</summary>
    public static DateOnly? WochenendStart(DateOnly datum) => Tag(datum) switch
    {
        Wochenendtag.Freitag => datum,
        Wochenendtag.Samstag => datum.AddDays(-1),
        Wochenendtag.Sonntag => datum.AddDays(-2),
        _ => null,
    };

    public static IEnumerable<DateOnly> TageDesWochenendes(DateOnly freitag)
    {
        yield return freitag;
        yield return freitag.AddDays(1);
        yield return freitag.AddDays(2);
    }

    /// <summary>Wochenendkontingent – fest 3 Punkte, unabhängig vom Pensum (§10.2).</summary>
    public static decimal Kontingent(int pensumProzent) => KontingentPunkte;
}

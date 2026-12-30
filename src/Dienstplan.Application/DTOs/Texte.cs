using System.Globalization;
using Dienstplan.Domain.Enums;

namespace Dienstplan.Application.DTOs;

/// <summary>Deutsche Anzeigetexte.</summary>
public static class Texte
{
    public static readonly CultureInfo Kultur = CultureInfo.GetCultureInfo("de-DE");

    public static string Diensttyp(Diensttyp typ) => typ == Domain.Enums.Diensttyp.Gyn ? "Gyn" : "Geburtshilfe";

    public static string Wochentag(DateOnly d) => Kultur.DateTimeFormat.GetDayName(d.DayOfWeek);

    public static string Monat(int monat) => Kultur.DateTimeFormat.GetMonthName(monat);

    /// <summary>Einheitliches Tabellenformat „Fr 01.01.2027“ (UI-032).</summary>
    public static string Datum(DateOnly d) => d.ToString("ddd dd.MM.yyyy", Kultur);

    /// <summary>„16.01.2027“ für einen Tag, sonst „16.01.–18.01.2027“ bzw. mit Jahr bei Jahreswechsel.</summary>
    public static string Zeitraum(DateOnly von, DateOnly bis) =>
        von == bis ? bis.ToString("dd.MM.yyyy", Kultur)
        : von.Year == bis.Year ? $"{von.ToString("dd.MM.", Kultur)}–{bis.ToString("dd.MM.yyyy", Kultur)}"
        : $"{von.ToString("dd.MM.yyyy", Kultur)}–{bis.ToString("dd.MM.yyyy", Kultur)}";

    /// <summary>Einzahl/Mehrzahl, z. B. „1 Dienst“ / „2 Dienste“.</summary>
    public static string Anzahl(int n, string einzahl, string mehrzahl) => $"{n} {(n == 1 ? einzahl : mehrzahl)}";

    public static string Abwesenheit(AbwesenheitsTyp t) => Domain.Entities.Absence.Bezeichnung(t);

    public static string Aktion(AenderungsAktion a) => a switch
    {
        AenderungsAktion.Generiert => "Plan generiert",
        AenderungsAktion.ManuellZugewiesen => "Manuelle Änderung",
        AenderungsAktion.Freigegeben => "Plan freigegeben",
        AenderungsAktion.Ersetzt => "Ersatz",
        AenderungsAktion.Getauscht => "Tausch",
        AenderungsAktion.Ausfall => "Ausfall",
        _ => a.ToString(),
    };

    public static string PlanStatus(PlanStatus? s) => s switch
    {
        Domain.Enums.PlanStatus.Entwurf => "Entwurf",
        Domain.Enums.PlanStatus.Freigegeben => "Freigegeben",
        Domain.Enums.PlanStatus.Archiviert => "Archiviert",
        _ => "Nicht geplant",
    };
}

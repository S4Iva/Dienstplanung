namespace Dienstplan.Domain.Rules;

/// <summary>
/// §26 Dienstsaldo (ohne Rundung):
/// Grundsoll = 4 × (Pensum / 100) × (verfügbare Tage / Tage im Monat) – Basis für das Monatsmaximum (abgerundet).
/// Saldo-Soll = Dienste im Monat × Gewicht / Summe aller Gewichte, Gewicht = Pensum × verfügbare Tage.
/// Damit verteilt das Saldo-Soll genau die tatsächlich anfallenden Dienste; die Summe aller Salden bleibt ausgeglichen.
/// </summary>
public static class SollRegel
{
    public static decimal Grundsoll(int pensumProzent, int verfuegbareTage, int tageImMonat) =>
        tageImMonat <= 0 || verfuegbareTage <= 0
            ? 0m
            : MonatsmaximumRegel.DiensteBeiVollzeit * (pensumProzent / 100m) * verfuegbareTage / tageImMonat;

    public static int Monatsmaximum(decimal grundsoll) => (int)Math.Floor(grundsoll);

    public static decimal Gewicht(int pensumProzent, int verfuegbareTage) => Math.Max(0, pensumProzent) * (decimal)Math.Max(0, verfuegbareTage);

    public static decimal AnteiligesSoll(decimal gewicht, decimal summeGewichte, int diensteImMonat) =>
        summeGewichte <= 0 || gewicht <= 0 ? 0m : diensteImMonat * gewicht / summeGewichte;

    /// <summary>Pro Kalendertag 1 × Gyn und 1 × Geburtshilfe.</summary>
    public static int DiensteImMonat(int jahr, int monat) => 2 * DateTime.DaysInMonth(jahr, monat);
}

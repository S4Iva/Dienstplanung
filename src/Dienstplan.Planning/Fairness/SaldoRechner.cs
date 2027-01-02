using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Planning.Fairness;

/// <summary>
/// §26 Dienstsaldo: verfügbare Tage, Grundsoll/Monatsmaximum, anteiliges Saldo-Soll und laufender Saldo.
/// Alle Werte ohne Rundung (decimal). Zwischenergebnisse werden im Kontext zwischengespeichert.
/// </summary>
public static class SaldoRechner
{
    /// <summary>Unterschiede des relativen Saldos (Vollzeit-Dienste) bis zu dieser Größe gelten als „vergleichbar“ (§26.4).</summary>
    public const decimal Toleranz = 0.5m;

    /// <summary>Tage im Monat, an denen die Person beschäftigt ist und keine sollmindernde Abwesenheit hat.</summary>
    public static int VerfuegbareTage(PlanungsKontext ctx, Person p, int jahr, int monat) =>
        ctx.Merke(("verfuegbar", p.Id, jahr, monat),
            () => VerfuegbareTage(p, jahr, monat, d => ctx.AbwesenheitenAm(p.Id, d).Any(a => a.IstSperrend)));

    public static int VerfuegbareTage(Person p, int jahr, int monat, Func<DateOnly, bool> abwesend)
    {
        var tage = DateTime.DaysInMonth(jahr, monat);
        var verfuegbar = 0;
        for (var t = 1; t <= tage; t++)
        {
            var d = new DateOnly(jahr, monat, t);
            if (p.IstBeschaeftigtAm(d) && p.KannAn(d) && !abwesend(d))
                verfuegbar++;
        }
        return verfuegbar;
    }

    public static decimal Grundsoll(PlanungsKontext ctx, Person p, int jahr, int monat) =>
        SollRegel.Grundsoll(p.PensumProzent, VerfuegbareTage(ctx, p, jahr, monat), DateTime.DaysInMonth(jahr, monat));

    public static int Monatsmaximum(PlanungsKontext ctx, Person p, int jahr, int monat) =>
        SollRegel.Monatsmaximum(Grundsoll(ctx, p, jahr, monat));

    /// <summary>Dienste über dem Monatsmaximum, die pro Person und Quartal ohne Warnung erlaubt sind.</summary>
    public const int FreieZusatzdiensteProQuartal = 1;

    /// <summary>Summe der Dienste über dem jeweiligen Monatsmaximum im Quartal von <paramref name="datum"/>, optional mit zusätzlichen Diensten in dessen Monat.</summary>
    public static int UeberMaximumImQuartal(PlanungsKontext ctx, Person p, DateOnly datum, int zusaetzlich = 0)
    {
        var ersterMonat = (datum.Month - 1) / 3 * 3 + 1;
        var summe = 0;
        for (var m = ersterMonat; m < ersterMonat + 3; m++)
        {
            var dienste = Belastung.DiensteImMonat(ctx, p.Id, datum.Year, m) + (m == datum.Month ? zusaetzlich : 0);
            summe += Math.Max(0, dienste - Monatsmaximum(ctx, p, datum.Year, m));
        }
        return summe;
    }

    /// <summary>Ein zusätzlicher Dienst am <paramref name="datum"/> bleibt im freien Quartalskontingent (keine Maximum-Warnung).</summary>
    public static bool ZusatzdienstFrei(PlanungsKontext ctx, Person p, DateOnly datum) =>
        UeberMaximumImQuartal(ctx, p, datum, zusaetzlich: 1) <= FreieZusatzdiensteProQuartal;

    /// <summary>Deaktivierte Personen werden nicht eingeplant und tragen daher kein Soll.</summary>
    public static decimal Gewicht(PlanungsKontext ctx, Person p, int jahr, int monat) =>
        p.Aktiv ? SollRegel.Gewicht(p.PensumProzent, VerfuegbareTage(ctx, p, jahr, monat)) : 0m;

    public static decimal Soll(PlanungsKontext ctx, Person p, int jahr, int monat)
    {
        var summe = ctx.Merke(("gewichte", 0, jahr, monat), () => ctx.Personen.Sum(x => Gewicht(ctx, x, jahr, monat)));
        return SollRegel.AnteiligesSoll(Gewicht(ctx, p, jahr, monat), summe, SollRegel.DiensteImMonat(jahr, monat));
    }

    /// <summary>Stand inkl. Vortrag, aller Dienste des Monats und des vollen Monatssolls.</summary>
    public static SaldoStand LaufenderStand(PlanungsKontext ctx, Person p, int jahr, int monat) =>
        ctx.SaldoVortrag(p.Id) + new SaldoStand(Soll(ctx, p, jahr, monat), Belastung.DiensteImMonat(ctx, p.Id, jahr, monat));

    public static decimal LaufenderSaldo(PlanungsKontext ctx, Person p, int jahr, int monat) =>
        LaufenderStand(ctx, p, jahr, monat).Saldo;

    /// <summary>
    /// Sainte-Laguë-Kennzahl (Divisor 0,5): (Dienste + 0,5) / Soll. Kleiner = stärker unterversorgt.
    /// Relativ zum Soll und damit unabhängig vom Pensum vergleichbar. Ohne Soll: keine Priorität.
    /// </summary>
    public static decimal Prioritaet(SaldoStand s) => s.Soll <= 0 ? decimal.MaxValue : (s.Dienste + 0.5m) / s.Soll;

    /// <summary>Relativer Saldo in Vollzeit-Diensten (Saldo ÷ Pensumfaktor), gedämpft nach Sainte-Laguë (+0,5).</summary>
    public static decimal RelativerSaldo(SaldoStand s, int pensumProzent) =>
        (s.Dienste + 0.5m - s.Soll) / Belastung.Pensumfaktor(pensumProzent);

    public static decimal RelativerSaldoAnzeige(decimal saldo, int pensumProzent) => saldo / Belastung.Pensumfaktor(pensumProzent);

    /// <summary>
    /// Vortrag aus den im Kontext bekannten Diensten: alle Monate vor dem Zielmonat, in denen geplant wurde.
    /// Wird verwendet, wenn kein extern berechneter (festgeschriebener) Vortrag übergeben wird.
    /// </summary>
    public static Dictionary<int, SaldoStand> VortragAusHistorie(PlanungsKontext ctx, int jahr, int monat)
    {
        var grenze = jahr * 12 + monat;
        var monate = ctx.AlleDienste()
            .Select(d => (d.Datum.Year, d.Datum.Month))
            .Where(m => m.Year * 12 + m.Month < grenze)
            .Distinct()
            .ToList();

        return ctx.Personen.ToDictionary(p => p.Id, p => monate.Aggregate(default(SaldoStand), (s, m) =>
            s + new SaldoStand(Soll(ctx, p, m.Year, m.Month), Belastung.DiensteImMonat(ctx, p.Id, m.Year, m.Month))));
    }

    /// <summary>Stufe für den Vergleich „gleicher oder vergleichbarer Saldo“.</summary>
    public static decimal Stufe(decimal saldo) => Math.Floor(saldo / Toleranz);
}

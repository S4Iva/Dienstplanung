using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Planning.Fairness;

/// <summary>Bewertung eines zulässigen Kandidaten nach weichen Regeln, Kopplung und Dienstsaldo (§8, §10, §11, §26, §27).</summary>
public sealed record KandidatenBewertung(
    Person Person,
    bool FreiWunsch,
    bool DreiInFolge,
    bool MaximumErreicht,
    bool TypAnteilErreicht,
    bool Dienstwunsch,
    bool Gekoppelt,
    bool BlockMoeglich,
    bool KontingentUeberschritten,
    decimal Saldo,
    decimal RelativerSaldo,
    decimal Prioritaet,
    decimal WochenendPunkteMonat,
    decimal WochenendPunkteJahrNormiert,
    int WochenendenJahr,
    int FeiertageJahr,
    int Zufall)
{
    public decimal SaldoStufe => SaldoRechner.Stufe(RelativerSaldo);

    /// <summary>Erstellt die Bewertung. Der Slot muss im Kontext frei sein.</summary>
    public static KandidatenBewertung Erstelle(PlanungsKontext ctx, Person p, DienstSlot slot, IRandomProvider zufall)
    {
        var d = slot.Datum;
        var monat = Belastung.DiensteImMonat(ctx, p.Id, d.Year, d.Month);
        var maximum = SaldoRechner.Monatsmaximum(ctx, p, d.Year, d.Month);
        var istWe = WochenendRegel.IstWochenende(d);
        var weMonat = istWe ? Belastung.WochenendPunkteImMonat(ctx, p.Id, d.Year, d.Month) : 0m;
        var stand = SaldoRechner.LaufenderStand(ctx, p, d.Year, d.Month);

        return new KandidatenBewertung(
            p,
            FreiWunsch: ctx.HatAbwesenheit(p.Id, d, AbwesenheitsTyp.FreiWunsch),
            DreiInFolge: Rules.DreiInFolge.Verletzt(ctx, p.Id, d),
            MaximumErreicht: monat >= maximum,
            TypAnteilErreicht: PruefeTypAnteil(ctx, p, slot, monat, maximum),
            Dienstwunsch: ctx.HatAbwesenheit(p.Id, d, AbwesenheitsTyp.Dienstwunsch),
            Gekoppelt: FreitagSonntag.IstGekoppelt(ctx, p.Id, d),
            BlockMoeglich: d.DayOfWeek == DayOfWeek.Friday && monat + 2 <= maximum && FreitagSonntag.SonntagMoeglich(ctx, p, d),
            KontingentUeberschritten: istWe && weMonat + WochenendRegel.Punkte(d) > WochenendRegel.Kontingent(p.PensumProzent),
            Saldo: stand.Saldo,
            RelativerSaldo: SaldoRechner.RelativerSaldo(stand, p.PensumProzent),
            Prioritaet: SaldoRechner.Prioritaet(stand),
            WochenendPunkteMonat: weMonat,
            WochenendPunkteJahrNormiert: istWe ? Belastung.WochenendPunkteImJahr(ctx, p.Id, d.Year) / Belastung.Pensumfaktor(p.PensumProzent) : 0m,
            WochenendenJahr: istWe ? Belastung.GearbeiteteWochenendenImJahr(ctx, p.Id, d.Year) : 0,
            FeiertageJahr: ctx.IstFeiertag(d) ? Belastung.FeiertagsdiensteImJahr(ctx, p.Id, d.Year) : 0,
            Zufall: zufall.Next(int.MaxValue));
    }

    /// <summary>
    /// Die Solldienste (bis zum Monatsmaximum) sollen bei Personen mit beiden Qualifikationen je zur Hälfte
    /// Gyn und Geburtshilfe sein (bei 4 Diensten: 2 + 2). Dienste darüber hinaus sind typunabhängig.
    /// </summary>
    public static bool PruefeTypAnteil(PlanungsKontext ctx, Person p, DienstSlot slot, int diensteImMonat, int maximum)
    {
        if (!p.KannGyn || !p.KannGeburtshilfe || diensteImMonat >= maximum)
            return false;
        var anteil = (maximum + 1) / 2;
        return Belastung.DiensteImMonat(ctx, p.Id, slot.Datum.Year, slot.Datum.Month, slot.Typ) >= anteil;
    }
}

/// <summary>§27 Freitag-Sonntag-Kopplung (weiche Regel).</summary>
public static class FreitagSonntag
{
    /// <summary>Sonntag, dessen Freitag-Dienst die Person bereits hat.</summary>
    public static bool IstGekoppelt(PlanungsKontext ctx, int personId, DateOnly datum) =>
        datum.DayOfWeek == DayOfWeek.Sunday && ctx.HatDienst(personId, datum.AddDays(-2));

    /// <summary>
    /// Könnte die Person zusätzlich zum Freitag auch den Sonntag übernehmen?
    /// Harte Regeln für einen freien Sonntag-Slot (beliebiger Diensttyp) und kein Frei-Wunsch am Sonntag.
    /// </summary>
    public static bool SonntagMoeglich(PlanungsKontext ctx, Person p, DateOnly freitag)
    {
        var sonntag = freitag.AddDays(2);
        if (ctx.HatAbwesenheit(p.Id, sonntag, AbwesenheitsTyp.FreiWunsch))
            return false;

        // Freitag + Sonntag dürfen keine Dreierfolge im 2-Tage-Takt bilden (z. B. Mi–Fr–So).
        if (DreiInFolge.Verletzt(ctx, p.Id, freitag, sonntag))
            return false;

        return Enum.GetValues<Diensttyp>().Any(typ =>
        {
            var slot = new DienstSlot(sonntag, typ);
            return ctx.PersonAm(slot) is null && HarteRegeln.PruefePerson(ctx, p, slot).Count == 0;
        });
    }
}

/// <summary>
/// Reihenfolge der Kandidaten (nach Prüfung aller harten Regeln):
/// 1. Frei-Wunsch nur ohne Alternative, 1a. keine drei Dienste im 2-Tage-Takt (§30), 2. zuerst alle bis zu ihrem Monatsmaximum,
/// 3. Sonntag nach eigenem Freitag (Kopplung), 3a. Solldienste je zur Hälfte Gyn/Geburtshilfe, 4. Dienstwunsch, 5. Freitag mit möglichem Sonntag (Block),
/// 6. Wochenendkontingent, 7. relativer Saldo (Stufe 0,5 Vollzeit-Dienste), 8. Wochenend-, 9. Feiertagsbelastung,
/// 10. Sainte-Laguë-Priorität, 11. Zufall.
/// Überbesetzung (alle am Maximum): Kopplung, Sainte-Laguë-Priorität, Zufall.
/// </summary>
public sealed class KandidatenVergleicher : IComparer<KandidatenBewertung>
{
    public static readonly KandidatenVergleicher Instanz = new();

    public int Compare(KandidatenBewertung? x, KandidatenBewertung? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return 1;
        if (y is null) return -1;

        int c;
        if ((c = x.FreiWunsch.CompareTo(y.FreiWunsch)) != 0) return c;
        if ((c = x.DreiInFolge.CompareTo(y.DreiInFolge)) != 0) return c;
        if ((c = x.MaximumErreicht.CompareTo(y.MaximumErreicht)) != 0) return c;
        if ((c = y.Gekoppelt.CompareTo(x.Gekoppelt)) != 0) return c;

        if (x.MaximumErreicht)
        {
            if ((c = x.Prioritaet.CompareTo(y.Prioritaet)) != 0) return c;
            return x.Zufall.CompareTo(y.Zufall);
        }

        if ((c = x.TypAnteilErreicht.CompareTo(y.TypAnteilErreicht)) != 0) return c;
        if ((c = y.Dienstwunsch.CompareTo(x.Dienstwunsch)) != 0) return c;
        if ((c = y.BlockMoeglich.CompareTo(x.BlockMoeglich)) != 0) return c;
        if ((c = x.KontingentUeberschritten.CompareTo(y.KontingentUeberschritten)) != 0) return c;
        if ((c = x.SaldoStufe.CompareTo(y.SaldoStufe)) != 0) return c;
        if ((c = x.WochenendPunkteMonat.CompareTo(y.WochenendPunkteMonat)) != 0) return c;
        if ((c = x.WochenendPunkteJahrNormiert.CompareTo(y.WochenendPunkteJahrNormiert)) != 0) return c;
        if ((c = x.WochenendenJahr.CompareTo(y.WochenendenJahr)) != 0) return c;
        if ((c = x.FeiertageJahr.CompareTo(y.FeiertageJahr)) != 0) return c;
        if ((c = x.Prioritaet.CompareTo(y.Prioritaet)) != 0) return c;
        return x.Zufall.CompareTo(y.Zufall);
    }
}

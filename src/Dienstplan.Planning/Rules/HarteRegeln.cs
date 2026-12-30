using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Planning.Rules;

/// <summary>Harte Regeln (§12). Werden niemals automatisch verletzt.</summary>
public static class HarteRegeln
{
    /// <summary>
    /// Prüft alle personenbezogenen harten Regeln für einen Slot.
    /// Die Erfahrungsregel betrifft die Paarung und wird separat über <see cref="PruefeErfahrung"/> geprüft.
    /// </summary>
    public static List<RegelVerstoss> PruefePerson(PlanungsKontext ctx, Person person, DienstSlot slot)
    {
        var v = new List<RegelVerstoss>();
        var datum = slot.Datum;

        if (!person.Aktiv)
            v.Add(new(RegelCode.Inaktiv, RegelSchwere.Hart, $"{person.Kuerzel} ist deaktiviert."));

        if (!person.IstBeschaeftigtAm(datum))
            v.Add(new(RegelCode.Beschaeftigung, RegelSchwere.Hart, $"{person.Kuerzel} ist am {datum:dd.MM.yyyy} nicht beschäftigt (Eintritt/Austritt)."));

        if (!person.KannAn(datum))
            v.Add(new(RegelCode.Wochentag, RegelSchwere.Hart, $"{person.Kuerzel} ist am {datum:dd.MM.yyyy} laut Wochentagsregel nicht verfügbar."));

        if (!person.IstQualifiziert(slot.Typ))
            v.Add(new(RegelCode.Qualifikation, RegelSchwere.Hart, $"{person.Kuerzel} ist nicht für {Anzeige.Typ(slot.Typ)} qualifiziert."));

        if (ctx.HatAbwesenheit(person.Id, datum, AbwesenheitsTyp.Urlaub))
            v.Add(new(RegelCode.Urlaub, RegelSchwere.Hart, $"{person.Kuerzel} hat am {datum:dd.MM.yyyy} Urlaub."));

        if (ctx.HatAbwesenheit(person.Id, datum, AbwesenheitsTyp.Ausfall))
            v.Add(new(RegelCode.Ausfall, RegelSchwere.Hart, $"{person.Kuerzel} ist am {datum:dd.MM.yyyy} ausgefallen."));

        if (ctx.AbwesenheitenAm(person.Id, datum).FirstOrDefault(a => a.IstSperrend && a.Typ is not (AbwesenheitsTyp.Urlaub or AbwesenheitsTyp.Ausfall)) is { } sonstige)
            v.Add(new(RegelCode.Abwesenheit, RegelSchwere.Hart, $"{person.Kuerzel} ist am {datum:dd.MM.yyyy} abwesend ({Absence.Bezeichnung(sonstige.Typ)})."));

        if (ctx.PersonAm(slot.Partner) == person.Id)
            v.Add(new(RegelCode.DoppelterDienstAmTag, RegelSchwere.Hart, $"{person.Kuerzel} hat am {datum:dd.MM.yyyy} bereits den {Anzeige.Typ(slot.Partner.Typ)}-Dienst."));

        if (ctx.HatDienst(person.Id, datum.AddDays(-1)) || ctx.HatDienst(person.Id, datum.AddDays(1)))
            v.Add(new(RegelCode.Ruhetag, RegelSchwere.Hart, $"{person.Kuerzel} hat am Vortag oder Folgetag einen Dienst (kein dienstfreier Tag dazwischen)."));

        if (VerletztFolgewochenende(ctx, person.Id, datum))
            v.Add(new(RegelCode.Folgewochenende, RegelSchwere.Folgewochenende, $"{person.Kuerzel}: Folgewochenendregel – das vorherige oder nächste Wochenende enthält bereits einen Dienst."));

        return v;
    }

    /// <summary>
    /// §10.3: Ein Dienst an einem Wochenende sperrt das unmittelbar folgende Wochenende vollständig.
    /// Symmetrisch geprüft, damit auch bereits geplante spätere Wochenenden (z. B. Folgemonat) berücksichtigt werden.
    /// </summary>
    public static bool VerletztFolgewochenende(PlanungsKontext ctx, int personId, DateOnly datum)
    {
        if (WochenendRegel.WochenendStart(datum) is not { } freitag)
            return false;

        return WochenendRegel.TageDesWochenendes(freitag.AddDays(-7))
            .Concat(WochenendRegel.TageDesWochenendes(freitag.AddDays(7)))
            .Any(d => ctx.HatDienst(personId, d));
    }

    /// <summary>§4: Jede unerfahrene Person benötigt am selben Tag eine im anderen Fachbereich erfahrene Person.</summary>
    public static bool ErfahrungZulaessig(Person? gyn, Person? geburtshilfe)
    {
        var gynOk = gyn is null || gyn.IstErfahren(Diensttyp.Gyn) || (geburtshilfe?.IstErfahren(Diensttyp.Geburtshilfe) ?? false);
        var ghOk = geburtshilfe is null || geburtshilfe.IstErfahren(Diensttyp.Geburtshilfe) || (gyn?.IstErfahren(Diensttyp.Gyn) ?? false);
        return gynOk && ghOk;
    }

    public static RegelVerstoss? PruefeErfahrung(Person kandidat, Diensttyp typ, Person? partner)
    {
        var (gyn, gh) = typ == Diensttyp.Gyn ? (kandidat, partner) : (partner, kandidat);
        if (ErfahrungZulaessig(gyn, gh))
            return null;

        var meldung = partner is null || !partner.IstErfahren(DienstSlot.AndererTyp(typ))
            ? $"{kandidat.Kuerzel} ist für {Anzeige.Typ(typ)} unerfahren; am selben Tag fehlt eine erfahrene Person im anderen Dienst."
            : $"{partner.Kuerzel} ist unerfahren und benötigt eine erfahrene Person im anderen Dienst.";
        return new(RegelCode.Erfahrung, RegelSchwere.Hart, meldung);
    }
}

internal static class Anzeige
{
    public static string Typ(Diensttyp typ) => typ == Diensttyp.Gyn ? "Gyn" : "Geburtshilfe";
}

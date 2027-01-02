using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Planning.Planner;

/// <summary>
/// Automatische Monatsplanung (§7, §8, §12, §14). Plant Tag für Tag genau einen Gyn- und einen Geburtshilfe-Dienst.
/// Harte Regeln wirken als Filter, weiche Regeln über die Kandidatenreihenfolge.
/// </summary>
public sealed class MonatsPlaner
{
    private readonly Func<int, IRandomProvider> _zufallFabrik;

    public MonatsPlaner(Func<int, IRandomProvider>? zufallFabrik = null)
    {
        _zufallFabrik = zufallFabrik ?? (seed => new SeededRandomProvider(seed));
    }

    public PlanungsErgebnis Plane(PlanungsEingabe e)
    {
        var zufall = _zufallFabrik(e.Seed);
        var ersterTag = new DateOnly(e.Jahr, e.Monat, 1);
        var letzterTag = ersterTag.AddMonths(1).AddDays(-1);
        bool ImMonat(DateOnly d) => d >= ersterTag && d <= letzterTag;

        var fixiert = (e.FixierteDienste ?? [])
            .Where(d => ImMonat(d.Datum) && d.PersonId.HasValue)
            .GroupBy(d => new DienstSlot(d.Datum, d.Typ))
            .ToDictionary(g => g.Key, g => g.First().PersonId!.Value);

        var ctx = PlanungsKontext.Erstelle(
            e.Personen,
            e.Abwesenheiten,
            e.Feiertage,
            e.BestehendeDienste.Where(d => !ImMonat(d.Datum)));
        ctx.MitSaldoVortrag(e.SaldoVortrag ?? SaldoRechner.VortragAusHistorie(ctx, e.Jahr, e.Monat));
        foreach (var (slot, pid) in fixiert)
            ctx.Setze(slot, pid);

        var ergebnis = new List<GeplanterDienst>();
        var hinweise = new List<string>();

        for (var tag = ersterTag; tag <= letzterTag; tag = tag.AddDays(1))
            PlaneTag(ctx, tag, fixiert, zufall, ergebnis, hinweise);

        return new PlanungsErgebnis(e.Jahr, e.Monat, e.Seed, ergebnis, hinweise);
    }

    private static void PlaneTag(
        PlanungsKontext ctx, DateOnly tag, IReadOnlyDictionary<DienstSlot, int> fixiert,
        IRandomProvider zufall, List<GeplanterDienst> ergebnis, List<string> hinweise)
    {
        var gynSlot = new DienstSlot(tag, Diensttyp.Gyn);
        var ghSlot = new DienstSlot(tag, Diensttyp.Geburtshilfe);
        var gynFix = fixiert.ContainsKey(gynSlot);
        var ghFix = fixiert.ContainsKey(ghSlot);

        KandidatenBewertung? gyn = null, gh = null;
        string? gynGrund = null, ghGrund = null;

        if (gynFix && ghFix)
        {
            // Beide Dienste manuell fixiert – nichts zu planen.
        }
        else if (gynFix || ghFix)
        {
            var offenerSlot = gynFix ? ghSlot : gynSlot;
            var partner = ctx.Person(fixiert[gynFix ? gynSlot : ghSlot]);
            var suche = KandidatenSuche.Finde(ctx, offenerSlot, zufall);
            var wahl = suche.Kandidaten.FirstOrDefault(k => HarteRegeln.PruefeErfahrung(k.Person, offenerSlot.Typ, partner) is null);
            var grund = wahl is null ? OffenGrund(suche, erfahrungFehlt: suche.Kandidaten.Count > 0) : null;
            if (gynFix) { gh = wahl; ghGrund = grund; } else { gyn = wahl; gynGrund = grund; }
        }
        else
        {
            var gynSuche = KandidatenSuche.Finde(ctx, gynSlot, zufall);
            var ghSuche = KandidatenSuche.Finde(ctx, ghSlot, zufall);
            (gyn, gh) = WaehlePaar(gynSuche.Kandidaten, ghSuche.Kandidaten);
            if (gyn is null) gynGrund = OffenGrund(gynSuche, erfahrungFehlt: gynSuche.Kandidaten.Count > 0);
            if (gh is null) ghGrund = OffenGrund(ghSuche, erfahrungFehlt: ghSuche.Kandidaten.Count > 0);
        }

        Uebernehme(ctx, gynSlot, gynFix ? fixiert[gynSlot] : null, gyn, gynGrund, ergebnis, hinweise);
        Uebernehme(ctx, ghSlot, ghFix ? fixiert[ghSlot] : null, gh, ghGrund, ergebnis, hinweise);

        if (tag.DayOfWeek == DayOfWeek.Sunday)
        {
            foreach (var typ in Enum.GetValues<Diensttyp>())
            {
                if (ctx.PersonAm(tag.AddDays(-2), typ) is { } fr && !ctx.HatDienst(fr, tag))
                    hinweise.Add($"{tag:dd.MM.yyyy}: Freitag-Sonntag-Kopplung für {ctx.Person(fr)?.Kuerzel} nicht möglich – Sonntag anders besetzt.");
            }
        }
    }

    /// <summary>
    /// Wählt die beste regelkonforme Paarung. Der Slot mit weniger Kandidaten wird zuerst bedient.
    /// Ist keine vollständige Paarung möglich, wird – falls vorhanden – eine erfahrene Person allein eingeteilt.
    /// </summary>
    internal static (KandidatenBewertung? Gyn, KandidatenBewertung? Gh) WaehlePaar(
        IReadOnlyList<KandidatenBewertung> gynListe, IReadOnlyList<KandidatenBewertung> ghListe)
    {
        var gynZuerst = gynListe.Count <= ghListe.Count;
        var (erste, zweite) = gynZuerst ? (gynListe, ghListe) : (ghListe, gynListe);
        var ersterTyp = gynZuerst ? Diensttyp.Gyn : Diensttyp.Geburtshilfe;
        var zweiterTyp = DienstSlot.AndererTyp(ersterTyp);

        bool Passt(KandidatenBewertung a, KandidatenBewertung b) =>
            a.Person.Id != b.Person.Id && HarteRegeln.PruefeErfahrung(a.Person, ersterTyp, b.Person) is null;

        // Sonntag mit gekoppelten Freitagspersonen: Paarung bevorzugen, die möglichst viele Kopplungen erhält (§27).
        if (erste.Any(k => k.Gekoppelt) || zweite.Any(k => k.Gekoppelt))
        {
            const int Tiefe = 12;
            var beste = erste.Take(Tiefe).SelectMany((a, i) => zweite.Take(Tiefe).Select((b, j) => (a, b, i, j)))
                .Where(t => Passt(t.a, t.b))
                .OrderByDescending(t => (t.a.Gekoppelt ? 1 : 0) + (t.b.Gekoppelt ? 1 : 0))
                .ThenBy(t => t.i).ThenBy(t => t.j)
                .Select(t => ((KandidatenBewertung, KandidatenBewertung)?)(t.a, t.b))
                .FirstOrDefault();
            if (beste is var (pa, pb))
                return gynZuerst ? (pa, pb) : (pb, pa);
        }

        foreach (var a in erste)
        {
            var b = zweite.FirstOrDefault(b => Passt(a, b));
            if (b is not null)
                return gynZuerst ? (a, b) : (b, a);
        }

        // Keine vollständige Paarung: nur eine erfahrene Person darf allein eingeteilt werden.
        var alleinErste = erste.FirstOrDefault(k => k.Person.IstErfahren(ersterTyp));
        if (alleinErste is not null)
            return gynZuerst ? (alleinErste, null) : (null, alleinErste);
        var alleinZweite = zweite.FirstOrDefault(k => k.Person.IstErfahren(zweiterTyp));
        if (alleinZweite is not null)
            return gynZuerst ? (null, alleinZweite) : (alleinZweite, null);

        return (null, null);
    }

    private static string OffenGrund(KandidatenErgebnis suche, bool erfahrungFehlt) => erfahrungFehlt
        ? "Keine regelkonforme Paarung: es fehlt eine erfahrene Person im anderen Dienst (Erfahrungsregel)."
        : $"Keine zulässige Person verfügbar ({suche.AusschlussText()}).";

    private static void Uebernehme(
        PlanungsKontext ctx, DienstSlot slot, int? fixPerson, KandidatenBewertung? wahl, string? grund,
        List<GeplanterDienst> ergebnis, List<string> hinweise)
    {
        if (fixPerson is { } fix)
        {
            ergebnis.Add(new(slot.Datum, slot.Typ, fix, DienstStatus.Besetzt, null, Fixiert: true, Ueberbesetzt: false));
            return;
        }

        if (wahl is null)
        {
            ergebnis.Add(new(slot.Datum, slot.Typ, null, DienstStatus.Offen, grund, Fixiert: false, Ueberbesetzt: false));
            hinweise.Add($"{slot.Datum:dd.MM.yyyy} {Anzeige.Typ(slot.Typ)}: OFFEN – {grund}");
            return;
        }

        // Erster Dienst über dem Maximum im Quartal ist frei (vor dem Setzen prüfen).
        var ueberMaximum = wahl.MaximumErreicht && !SaldoRechner.ZusatzdienstFrei(ctx, wahl.Person, slot.Datum);
        ctx.Setze(slot, wahl.Person.Id);
        ergebnis.Add(new(slot.Datum, slot.Typ, wahl.Person.Id, DienstStatus.Besetzt, null, Fixiert: false, Ueberbesetzt: ueberMaximum));
        if (ueberMaximum)
            hinweise.Add($"{slot.Datum:dd.MM.yyyy} {Anzeige.Typ(slot.Typ)}: {wahl.Person.Kuerzel} über Monatsmaximum eingeplant (Mehrbedarf, fair verteilt).");
        if (wahl.DreiInFolge)
            hinweise.Add($"{slot.Datum:dd.MM.yyyy} {Anzeige.Typ(slot.Typ)}: {wahl.Person.Kuerzel} hat drei Dienste im 2-Tage-Takt – keine Alternative.");
        if (wahl.FreiWunsch)
            hinweise.Add($"{slot.Datum:dd.MM.yyyy} {Anzeige.Typ(slot.Typ)}: Frei-Wunsch von {wahl.Person.Kuerzel} mangels Alternative übergangen.");
    }
}

using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Planning.Replacement;

public sealed record ErsatzVorschlag(Person Person, int Rang, IReadOnlyList<RegelVerstoss> Warnungen, bool Ueberbesetzung);

public sealed record TauschVorschlag(DienstSlot Ziel, DienstSlot Gegenstueck, int? PersonZiel, int? PersonGegenstueck, IReadOnlyList<RegelVerstoss> Warnungen);

public sealed record TauschPruefung(IReadOnlyList<RegelVerstoss> Verstoesse)
{
    public bool Zulaessig => Verstoesse.All(v => v.Schwere == RegelSchwere.Weich);
    public IEnumerable<RegelVerstoss> Warnungen => Verstoesse.Where(v => v.Schwere == RegelSchwere.Weich);
}

/// <summary>§16: Ersatzvorschläge bei Ausfall und Tauschvorschläge.</summary>
public static class ErsatzFinder
{
    /// <summary>
    /// Liefert regelkonforme Ersatzpersonen für einen Slot. Die bisherige Besetzung gilt als nicht verfügbar
    /// (temporärer Ausfall am Tag des Dienstes). Harte Regeln inkl. Folgewochenende werden nie verletzt.
    /// </summary>
    public static List<ErsatzVorschlag> FindeErsatz(PlanungsKontext ctx, DienstSlot slot, IRandomProvider zufall)
    {
        var probe = MitAusfall(ctx, slot, out var bisher);
        probe.Setze(slot, null);
        var partner = probe.PersonAm(slot.Partner) is { } pid ? probe.Person(pid) : null;
        var suche = KandidatenSuche.Finde(probe, slot, zufall, bisher is { } b ? new HashSet<int> { b } : null);

        return suche.Kandidaten
            .Where(k => HarteRegeln.PruefeErfahrung(k.Person, slot.Typ, partner) is null)
            .Select((k, i) => new ErsatzVorschlag(k.Person, i + 1, WeicheRegeln.Pruefe(probe, k.Person, slot), k.MaximumErreicht && !SaldoRechner.ZusatzdienstFrei(probe, k.Person, slot.Datum)))
            .ToList();
    }

    /// <summary>
    /// Prüft den Tausch zweier Slots: Person aus <paramref name="a"/> übernimmt <paramref name="b"/> und umgekehrt.
    /// </summary>
    public static TauschPruefung PruefeTausch(PlanungsKontext ctx, DienstSlot a, DienstSlot b)
    {
        var verstoesse = new List<RegelVerstoss>();
        if (a == b)
        {
            verstoesse.Add(new(RegelCode.DoppelterDienstAmTag, RegelSchwere.Hart, "Ein Dienst kann nicht mit sich selbst getauscht werden."));
            return new TauschPruefung(verstoesse);
        }

        var pa = ctx.PersonAm(a);
        var pb = ctx.PersonAm(b);
        var gleicherMonat = a.Datum.Year == b.Datum.Year && a.Datum.Month == b.Datum.Month;
        var probe = ctx.Klonen();
        probe.Setze(a, null);
        probe.Setze(b, null);
        probe.Setze(b, pa);
        probe.Setze(a, pb);

        // Zustand nach dem Tausch prüfen. Personenregeln sehen den eigenen Slot nicht, weiche Regeln erwarten ihn frei.
        foreach (var (slot, pid) in new[] { (b, pa), (a, pb) })
        {
            if (pid is not { } id) continue;
            var person = probe.Person(id)!;
            verstoesse.AddRange(HarteRegeln.PruefePerson(probe, person, slot).Select(v => v with { Schwere = RegelSchwere.Hart }));
            probe.Setze(slot, null);
            // Tausch im selben Monat ändert die Dienstanzahl nicht – keine Monatsmaximum-Warnung.
            verstoesse.AddRange(WeicheRegeln.Pruefe(probe, person, slot)
                .Where(v => !(gleicherMonat && v.Code == RegelCode.Monatsmaximum)));
            probe.Setze(slot, id);
        }

        foreach (var tag in new[] { a.Datum, b.Datum }.Distinct())
        {
            var gyn = probe.PersonAm(tag, Diensttyp.Gyn) is { } g ? probe.Person(g) : null;
            var gh = probe.PersonAm(tag, Diensttyp.Geburtshilfe) is { } h ? probe.Person(h) : null;
            if (!HarteRegeln.ErfahrungZulaessig(gyn, gh))
                verstoesse.Add(new(RegelCode.Erfahrung, RegelSchwere.Hart, $"Nach dem Tausch fehlt am {tag:dd.MM.yyyy} eine erfahrene Person."));
        }

        return new TauschPruefung(verstoesse.Distinct().ToList());
    }

    /// <summary>
    /// Sucht zulässige Tauschpartner im selben Monat für einen Slot, dessen Besetzung am Diensttag ausfällt.
    /// Die ausgefallene Person übernimmt dafür den Dienst des Tauschpartners an einem anderen Tag.
    /// </summary>
    public static List<TauschVorschlag> FindeTausch(PlanungsKontext ctx, DienstSlot ziel)
    {
        var probe = MitAusfall(ctx, ziel, out _);
        var vorschlaege = new List<TauschVorschlag>();
        var ersterTag = new DateOnly(ziel.Datum.Year, ziel.Datum.Month, 1);
        var letzterTag = ersterTag.AddMonths(1).AddDays(-1);

        foreach (var eintrag in probe.AlleDienste()
                     .Where(d => d.Datum >= ersterTag && d.Datum <= letzterTag && d.Datum != ziel.Datum && d.PersonId.HasValue)
                     .OrderBy(d => Math.Abs(d.Datum.DayNumber - ziel.Datum.DayNumber)).ThenBy(d => d.Typ))
        {
            var gegen = new DienstSlot(eintrag.Datum, eintrag.Typ);
            var pruefung = PruefeTausch(probe, ziel, gegen);
            if (pruefung.Zulaessig)
                vorschlaege.Add(new TauschVorschlag(ziel, gegen, probe.PersonAm(ziel), eintrag.PersonId, pruefung.Warnungen.ToList()));
        }

        return vorschlaege;
    }

    /// <summary>Kopie des Kontexts, in der die bisherige Besetzung am Diensttag als ausgefallen gilt.</summary>
    private static PlanungsKontext MitAusfall(PlanungsKontext ctx, DienstSlot slot, out int? bisher)
    {
        var probe = ctx.Klonen();
        bisher = probe.PersonAm(slot);
        if (bisher is { } b)
            probe.FuegeAbwesenheitHinzu(new Absence { PersonId = b, Von = slot.Datum, Bis = slot.Datum, Typ = AbwesenheitsTyp.Ausfall });
        return probe;
    }
}

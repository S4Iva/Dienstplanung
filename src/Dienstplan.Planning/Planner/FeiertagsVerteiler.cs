using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Planning.Planner;

/// <param name="AlleFeiertage">Feiertage des Zieljahres und der Vorjahre (für „gleicher Feiertag im Vorjahr“).</param>
/// <param name="Historie">Dienste der Vorjahre und bereits bestehende Dienste rund um das Zieljahr.</param>
public sealed record FeiertagsEingabe(
    int Jahr,
    int Seed,
    IReadOnlyCollection<Person> Personen,
    IReadOnlyCollection<Absence> Abwesenheiten,
    IReadOnlyCollection<Holiday> AlleFeiertage,
    IReadOnlyCollection<DienstEintrag> Historie);

public sealed record FeiertagsVorschlag(DateOnly Datum, string Feiertag, Diensttyp Typ, int? PersonId, string? Grund);

/// <summary>
/// §28 Verteilt alle Feiertagsdienste eines Jahres vorab.
/// Reihenfolge: harte Regeln → kein Frei-Wunsch → nicht derselbe Feiertag wie im Vorjahr →
/// geringste gewichtete Feiertagsbelastung der letzten Jahre (relativ zum Pensum) → Zufall (Seed).
/// </summary>
public static class FeiertagsVerteiler
{
    /// <summary>§31.3: Gewicht der Vorjahre: laufendes Jahr 1,0 · Vorjahr 1,0 · vor 2 Jahren 0,75 (Rückblick 2 Jahre).</summary>
    public static readonly IReadOnlyList<decimal> JahresGewichte = [1.0m, 1.0m, 0.75m];

    public static int JahreRueckblick => JahresGewichte.Count - 1;

    public static List<FeiertagsVorschlag> Verteile(FeiertagsEingabe e)
    {
        var zufall = new SeededRandomProvider(e.Seed);
        var feiertage = e.AlleFeiertage.Where(f => f.Aktiv && f.Datum.Year == e.Jahr).OrderBy(f => f.Datum).ToList();
        var ctx = PlanungsKontext.Erstelle(e.Personen, e.Abwesenheiten, e.AlleFeiertage, e.Historie);
        var vorjahrNamen = e.AlleFeiertage.Where(f => f.Datum.Year == e.Jahr - 1)
            .ToLookup(f => f.Bezeichnung.Trim(), f => f.Datum, StringComparer.CurrentCultureIgnoreCase);
        var historieAmFeiertag = e.AlleFeiertage.Where(f => f.Aktiv && f.Datum.Year >= e.Jahr - JahreRueckblick && f.Datum.Year < e.Jahr)
            .Select(f => f.Datum).ToHashSet();

        var ergebnis = new List<FeiertagsVorschlag>();
        foreach (var ft in feiertage)
        {
            var vorjahr = vorjahrNamen[ft.Bezeichnung.Trim()].ToList();
            var slots = Enum.GetValues<Diensttyp>().Select(t => new DienstSlot(ft.Datum, t)).ToList();
            var bereits = slots.Where(s => ctx.PersonAm(s).HasValue).ToList();
            foreach (var s in bereits)
                ergebnis.Add(new(ft.Datum, ft.Bezeichnung, s.Typ, ctx.PersonAm(s), "bereits geplant"));

            var offen = slots.Except(bereits).ToList();
            if (offen.Count == 0) continue;

            List<Bewertung> Kandidaten(DienstSlot slot) => ctx.AktivePersonen
                .Where(p => HarteRegeln.PruefePerson(ctx, p, slot).Count == 0)
                .Select(p => Bewerte(ctx, p, ft.Datum, vorjahr, historieAmFeiertag, e.Jahr, zufall))
                .OrderBy(b => b.FreiWunsch).ThenBy(b => b.GleicherFeiertagVorjahr).ThenBy(b => b.Belastung).ThenBy(b => b.Zufall)
                .ToList();

            if (offen.Count == 2)
            {
                var gyn = Kandidaten(slots[0]);
                var gh = Kandidaten(slots[1]);
                var (a, b) = WaehlePaar(gyn, gh);
                Setze(ctx, ergebnis, ft, slots[0], a, gyn.Count == 0);
                Setze(ctx, ergebnis, ft, slots[1], b, gh.Count == 0);
            }
            else
            {
                var slot = offen[0];
                var partner = ctx.PersonAm(slot.Partner) is { } pid ? ctx.Person(pid) : null;
                var wahl = Kandidaten(slot).FirstOrDefault(k => HarteRegeln.PruefeErfahrung(k.Person, slot.Typ, partner) is null);
                Setze(ctx, ergebnis, ft, slot, wahl, wahl is null);
            }
        }

        return ergebnis;
    }

    /// <summary>
    /// Prüft Vorgaben (z. B. Feiertagszuteilungen) gegen alle harten Regeln im gegebenen Kontext.
    /// Gültige Vorgaben werden im Kontext gesetzt; ungültige liefern einen Hinweis.
    /// </summary>
    public static (List<DienstEintrag> Gueltig, List<string> Hinweise) PruefeVorgaben(PlanungsKontext ctx, IEnumerable<DienstEintrag> vorgaben)
    {
        var gueltig = new List<DienstEintrag>();
        var hinweise = new List<string>();
        foreach (var v in vorgaben.Where(v => v.PersonId.HasValue).OrderBy(v => v.Datum).ThenBy(v => v.Typ))
        {
            var slot = new DienstSlot(v.Datum, v.Typ);
            if (ctx.PersonAm(slot).HasValue) continue;
            var person = ctx.Person(v.PersonId!.Value);
            if (person is null) continue;

            var partner = ctx.PersonAm(slot.Partner) is { } pid ? ctx.Person(pid) : null;
            var verstoesse = HarteRegeln.PruefePerson(ctx, person, slot);
            if (HarteRegeln.PruefeErfahrung(person, slot.Typ, partner) is { } erfahrung)
                verstoesse.Add(erfahrung);

            if (verstoesse.Count > 0)
            {
                hinweise.Add($"{v.Datum:dd.MM.yyyy} {(v.Typ == Diensttyp.Gyn ? "Gyn" : "Geburtshilfe")}: Feiertagszuteilung für {person.Kuerzel} entfällt – {verstoesse[0].Meldung}");
                continue;
            }

            ctx.Setze(slot, person.Id);
            gueltig.Add(v);
        }
        return (gueltig, hinweise);
    }

    private sealed record Bewertung(Person Person, bool FreiWunsch, bool GleicherFeiertagVorjahr, decimal Belastung, int Zufall);

    private static Bewertung Bewerte(
        PlanungsKontext ctx, Person p, DateOnly datum, IReadOnlyCollection<DateOnly> vorjahr, HashSet<DateOnly> historie, int jahr, IRandomProvider zufall)
    {
        var belastung = 0m;
        foreach (var tag in ctx.DienstTage(p.Id))
        {
            var abstand = jahr - tag.Year;
            if (abstand >= 0 && abstand <= JahreRueckblick && (abstand == 0 ? ctx.IstFeiertag(tag) : historie.Contains(tag)))
                belastung += JahresGewichte[abstand];
        }

        return new Bewertung(
            p,
            ctx.HatAbwesenheit(p.Id, datum, AbwesenheitsTyp.FreiWunsch),
            vorjahr.Any(d => ctx.HatDienst(p.Id, d)),
            belastung / Belastung.Pensumfaktor(p.PensumProzent),
            zufall.Next(int.MaxValue));
    }

    private static (Bewertung? Gyn, Bewertung? Gh) WaehlePaar(List<Bewertung> gyn, List<Bewertung> gh)
    {
        foreach (var a in gyn)
        {
            var b = gh.FirstOrDefault(b => b.Person.Id != a.Person.Id && HarteRegeln.ErfahrungZulaessig(a.Person, b.Person));
            if (b is not null)
                return (a, b);
        }

        var allein = gyn.FirstOrDefault(k => k.Person.IstErfahren(Diensttyp.Gyn));
        if (allein is not null) return (allein, null);
        return (null, gh.FirstOrDefault(k => k.Person.IstErfahren(Diensttyp.Geburtshilfe)));
    }

    private static void Setze(PlanungsKontext ctx, List<FeiertagsVorschlag> ergebnis, Holiday ft, DienstSlot slot, Bewertung? wahl, bool keinKandidat)
    {
        if (wahl is null)
        {
            ergebnis.Add(new(ft.Datum, ft.Bezeichnung, slot.Typ, null,
                keinKandidat ? "Keine zulässige Person verfügbar – wird in der Monatsplanung erneut versucht." : "Keine regelkonforme Paarung (Erfahrungsregel)."));
            return;
        }

        ctx.Setze(slot, wahl.Person.Id);
        ergebnis.Add(new(ft.Datum, ft.Bezeichnung, slot.Typ, wahl.Person.Id, null));
    }
}

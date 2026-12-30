using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Planning.Fairness;

public sealed record PersonJahresStatistik(
    int PersonId,
    string Kuerzel,
    int PensumProzent,
    bool Aktiv,
    int Gesamt,
    int Gyn,
    int Geburtshilfe,
    IReadOnlyList<int> ProMonat,
    int Freitage,
    int Samstage,
    int Sonntage,
    decimal WochenendPunkte,
    int Wochenenden,
    int Feiertage,
    decimal VerhaeltnisZumPensum);

/// <summary>§18 Jahresstatistik. Ein Wochenendfeiertag zählt in beiden Kategorien, in der Gesamtzahl einmal (§11).</summary>
public static class StatistikRechner
{
    public static List<PersonJahresStatistik> Berechne(
        int jahr, IEnumerable<Person> personen, IEnumerable<DienstEintrag> dienste, IEnumerable<Holiday> feiertage)
    {
        var feiertagsDaten = feiertage.Where(f => f.Aktiv).Select(f => f.Datum).ToHashSet();
        var nachPerson = dienste
            .Where(d => d.PersonId.HasValue && d.Datum.Year == jahr)
            .GroupBy(d => d.PersonId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        return personen.OrderBy(p => p.Kuerzel, StringComparer.CurrentCultureIgnoreCase).Select(p =>
        {
            var liste = nachPerson.GetValueOrDefault(p.Id) ?? [];
            var daten = liste.Select(d => d.Datum).ToList();
            var proMonat = Enumerable.Range(1, 12).Select(m => liste.Count(d => d.Datum.Month == m)).ToArray();
            return new PersonJahresStatistik(
                p.Id,
                p.Kuerzel,
                p.PensumProzent,
                p.Aktiv,
                Gesamt: liste.Count,
                Gyn: liste.Count(d => d.Typ == Diensttyp.Gyn),
                Geburtshilfe: liste.Count(d => d.Typ == Diensttyp.Geburtshilfe),
                ProMonat: proMonat,
                Freitage: daten.Count(d => d.DayOfWeek == DayOfWeek.Friday),
                Samstage: daten.Count(d => d.DayOfWeek == DayOfWeek.Saturday),
                Sonntage: daten.Count(d => d.DayOfWeek == DayOfWeek.Sunday),
                WochenendPunkte: WochenendRegel.Punkte(daten),
                Wochenenden: daten.Select(WochenendRegel.WochenendStart).Where(s => s.HasValue).Distinct().Count(),
                Feiertage: daten.Count(feiertagsDaten.Contains),
                VerhaeltnisZumPensum: Math.Round(liste.Count / Belastung.Pensumfaktor(p.PensumProzent), 2));
        }).ToList();
    }
}

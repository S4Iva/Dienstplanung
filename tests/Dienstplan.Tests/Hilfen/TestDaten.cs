using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Tests.Hilfen;

public static class TestDaten
{
    public static Person P(int id, int pensum = 100, bool gyn = true, bool gh = true, bool erfGyn = true, bool erfGh = true, bool aktiv = true) => new()
    {
        Id = id,
        Kuerzel = $"P{id:00}",
        PensumProzent = pensum,
        KannGyn = gyn,
        KannGeburtshilfe = gh,
        ErfahrenGyn = erfGyn,
        ErfahrenGeburtshilfe = erfGh,
        Aktiv = aktiv,
    };

    public static List<Person> Team(int anzahl, int pensum = 100) =>
        Enumerable.Range(1, anzahl).Select(i => P(i, pensum)).ToList();

    public static Absence Abw(int personId, DateOnly von, DateOnly bis, AbwesenheitsTyp typ) =>
        new() { PersonId = personId, Von = von, Bis = bis, Typ = typ };

    public static Absence Abw(int personId, DateOnly tag, AbwesenheitsTyp typ) => Abw(personId, tag, tag, typ);

    public static DateOnly D(int jahr, int monat, int tag) => new(jahr, monat, tag);

    public static PlanungsEingabe Eingabe(
        int jahr, int monat, IReadOnlyCollection<Person> personen,
        IReadOnlyCollection<Absence>? abw = null, IReadOnlyCollection<Holiday>? feiertage = null,
        IReadOnlyCollection<DienstEintrag>? bestehende = null, int seed = 42,
        IReadOnlyCollection<DienstEintrag>? fixiert = null) =>
        new(jahr, monat, seed, personen, abw ?? [], feiertage ?? [], bestehende ?? [], fixiert);

    public static PlanungsErgebnis Plane(PlanungsEingabe e) => new MonatsPlaner().Plane(e);

    public static IEnumerable<DienstEintrag> AlsEintraege(this PlanungsErgebnis e) =>
        e.Dienste.Select(d => new DienstEintrag(d.Datum, d.Typ, d.PersonId));
}

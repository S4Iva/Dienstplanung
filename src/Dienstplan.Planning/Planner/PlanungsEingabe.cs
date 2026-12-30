using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;

namespace Dienstplan.Planning.Planner;

/// <param name="BestehendeDienste">Dienste außerhalb des Zielmonats (Vormonat, Folgemonat, übriges Jahr).</param>
/// <param name="FixierteDienste">Dienste im Zielmonat, die erhalten bleiben (z. B. manuelle Änderungen).</param>
/// <param name="SaldoVortrag">Kumuliertes Soll und Dienste je Person bis Ende Vormonat (§26).</param>
public sealed record PlanungsEingabe(
    int Jahr,
    int Monat,
    int Seed,
    IReadOnlyCollection<Person> Personen,
    IReadOnlyCollection<Absence> Abwesenheiten,
    IReadOnlyCollection<Holiday> Feiertage,
    IReadOnlyCollection<DienstEintrag> BestehendeDienste,
    IReadOnlyCollection<DienstEintrag>? FixierteDienste = null,
    IReadOnlyDictionary<int, SaldoStand>? SaldoVortrag = null);

public sealed record GeplanterDienst(
    DateOnly Datum,
    Diensttyp Typ,
    int? PersonId,
    DienstStatus Status,
    string? OffenGrund,
    bool Fixiert,
    bool Ueberbesetzt);

public sealed record PlanungsErgebnis(int Jahr, int Monat, int Seed, IReadOnlyList<GeplanterDienst> Dienste, IReadOnlyList<string> Hinweise)
{
    public IEnumerable<GeplanterDienst> OffeneDienste => Dienste.Where(d => d.Status == DienstStatus.Offen);
}

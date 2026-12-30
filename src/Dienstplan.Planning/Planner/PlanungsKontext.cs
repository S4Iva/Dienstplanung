using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Fairness;

namespace Dienstplan.Planning.Planner;

/// <summary>
/// In-Memory-Zustand für Planung und Regelprüfung: Personen, Abwesenheiten, Feiertage
/// und alle bekannten Dienstbelegungen (auch aus anderen Monaten).
/// </summary>
public sealed class PlanungsKontext
{
    private readonly Dictionary<int, Person> _personen;
    private readonly Dictionary<int, List<Absence>> _abwesenheiten;
    private readonly Dictionary<DateOnly, Holiday> _feiertage;
    private readonly Dictionary<DienstSlot, int> _belegung;
    private readonly Dictionary<int, HashSet<DateOnly>> _dienstTage;
    private Dictionary<int, SaldoStand> _saldoVortrag = [];
    private readonly Dictionary<object, object> _cache = [];

    /// <summary>Zwischenspeicher für belegungsunabhängige Berechnungen (z. B. verfügbare Tage, Soll-Gewichte).</summary>
    public T Merke<T>(object schluessel, Func<T> berechne) where T : notnull
    {
        if (_cache.TryGetValue(schluessel, out var wert))
            return (T)wert;
        var neu = berechne();
        _cache[schluessel] = neu;
        return neu;
    }

    private PlanungsKontext(
        Dictionary<int, Person> personen,
        Dictionary<int, List<Absence>> abwesenheiten,
        Dictionary<DateOnly, Holiday> feiertage,
        Dictionary<DienstSlot, int> belegung,
        Dictionary<int, HashSet<DateOnly>> dienstTage)
    {
        _personen = personen;
        _abwesenheiten = abwesenheiten;
        _feiertage = feiertage;
        _belegung = belegung;
        _dienstTage = dienstTage;
    }

    public static PlanungsKontext Erstelle(
        IEnumerable<Person> personen,
        IEnumerable<Absence>? abwesenheiten = null,
        IEnumerable<Holiday>? feiertage = null,
        IEnumerable<DienstEintrag>? dienste = null)
    {
        var ctx = new PlanungsKontext(
            personen.ToDictionary(p => p.Id),
            (abwesenheiten ?? []).GroupBy(a => a.PersonId).ToDictionary(g => g.Key, g => g.ToList()),
            (feiertage ?? []).Where(f => f.Aktiv).GroupBy(f => f.Datum).ToDictionary(g => g.Key, g => g.First()),
            [],
            []);
        foreach (var d in dienste ?? [])
            ctx.Setze(new DienstSlot(d.Datum, d.Typ), d.PersonId);
        return ctx;
    }

    public PlanungsKontext Klonen() => new(
        new Dictionary<int, Person>(_personen),
        _abwesenheiten.ToDictionary(kv => kv.Key, kv => kv.Value.ToList()),
        new Dictionary<DateOnly, Holiday>(_feiertage),
        new Dictionary<DienstSlot, int>(_belegung),
        _dienstTage.ToDictionary(kv => kv.Key, kv => new HashSet<DateOnly>(kv.Value)))
    {
        _saldoVortrag = new Dictionary<int, SaldoStand>(_saldoVortrag),
    };

    /// <summary>
    /// Kumulierter Dienstsaldo je Person bis zum Ende des Vormonats des geplanten Monats (inkl. Übertrag aus Vorjahren).
    /// </summary>
    public SaldoStand SaldoVortrag(int personId) => _saldoVortrag.GetValueOrDefault(personId);

    public PlanungsKontext MitSaldoVortrag(IReadOnlyDictionary<int, SaldoStand>? vortrag)
    {
        _saldoVortrag = vortrag is null ? [] : new Dictionary<int, SaldoStand>(vortrag);
        return this;
    }

    public IReadOnlyCollection<Person> Personen => _personen.Values;

    public Person? Person(int id) => _personen.GetValueOrDefault(id);

    public IEnumerable<Person> AktivePersonen => _personen.Values.Where(p => p.Aktiv).OrderBy(p => p.Id);

    public bool IstFeiertag(DateOnly datum) => _feiertage.ContainsKey(datum);

    public Holiday? Feiertag(DateOnly datum) => _feiertage.GetValueOrDefault(datum);

    public IEnumerable<Absence> AbwesenheitenAm(int personId, DateOnly datum) =>
        _abwesenheiten.TryGetValue(personId, out var liste) ? liste.Where(a => a.Umfasst(datum)) : [];

    public bool HatAbwesenheit(int personId, DateOnly datum, AbwesenheitsTyp typ) =>
        AbwesenheitenAm(personId, datum).Any(a => a.Typ == typ);

    public void FuegeAbwesenheitHinzu(Absence abwesenheit)
    {
        _cache.Clear();
        if (!_abwesenheiten.TryGetValue(abwesenheit.PersonId, out var liste))
            _abwesenheiten[abwesenheit.PersonId] = liste = [];
        liste.Add(abwesenheit);
    }

    public int? PersonAm(DienstSlot slot) => _belegung.TryGetValue(slot, out var id) ? id : null;

    public int? PersonAm(DateOnly datum, Diensttyp typ) => PersonAm(new DienstSlot(datum, typ));

    public bool HatDienst(int personId, DateOnly datum) =>
        _dienstTage.TryGetValue(personId, out var tage) && tage.Contains(datum);

    public IEnumerable<DateOnly> DienstTage(int personId) =>
        _dienstTage.TryGetValue(personId, out var tage) ? tage : [];

    public IEnumerable<DienstEintrag> AlleDienste() =>
        _belegung.Select(kv => new DienstEintrag(kv.Key.Datum, kv.Key.Typ, kv.Value));

    /// <summary>Setzt die Belegung eines Slots; null gibt den Slot frei.</summary>
    public void Setze(DienstSlot slot, int? personId)
    {
        if (_belegung.TryGetValue(slot, out var alt))
        {
            _belegung.Remove(slot);
            if (_dienstTage.TryGetValue(alt, out var tage) && PersonAm(slot.Partner) != alt)
                tage.Remove(slot.Datum);
        }

        if (personId is { } neu)
        {
            _belegung[slot] = neu;
            if (!_dienstTage.TryGetValue(neu, out var tage))
                _dienstTage[neu] = tage = [];
            tage.Add(slot.Datum);
        }
    }
}

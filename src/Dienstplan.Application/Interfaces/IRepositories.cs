using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;

namespace Dienstplan.Application.Interfaces;

public interface IPersonRepository
{
    Task<List<Person>> GetAllAsync(bool nurAktive = false, CancellationToken ct = default);
    Task<Person?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> KuerzelExistiertAsync(string kuerzel, int? ausserId = null, CancellationToken ct = default);
    Task<bool> HatDiensteAsync(int personId, CancellationToken ct = default);
    Task<Person> AddAsync(Person person, CancellationToken ct = default);
    Task UpdateAsync(Person person, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IAbsenceRepository
{
    Task<List<Absence>> GetAllAsync(CancellationToken ct = default);
    Task<List<Absence>> GetImZeitraumAsync(DateOnly von, DateOnly bis, CancellationToken ct = default);
    Task<Absence> AddAsync(Absence absence, CancellationToken ct = default);
    Task UpdateAsync(Absence absence, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IHolidayRepository
{
    Task<List<Holiday>> GetAllAsync(CancellationToken ct = default);
    Task<List<Holiday>> GetImZeitraumAsync(DateOnly von, DateOnly bis, CancellationToken ct = default);
    Task<bool> DatumExistiertAsync(DateOnly datum, int? ausserId = null, CancellationToken ct = default);
    Task<Holiday> AddAsync(Holiday holiday, CancellationToken ct = default);
    Task UpdateAsync(Holiday holiday, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

public interface IPlanRepository
{
    /// <summary>Aktuelle (nicht archivierte) Planversion eines Monats inklusive Dienste und Personen.</summary>
    Task<PlanVersion?> GetAktuellePlanVersionAsync(int jahr, int monat, CancellationToken ct = default);

    /// <summary>Dienste aller nicht archivierten Planversionen im Zeitraum.</summary>
    Task<List<Duty>> GetDutiesAsync(DateOnly von, DateOnly bis, CancellationToken ct = default);

    Task<Duty?> GetDutyAsync(int id, CancellationToken ct = default);

    /// <summary>Speichert eine neue Planversion und archiviert vorhandene Versionen desselben Monats in einer Transaktion.</summary>
    Task<PlanVersion> SpeichereNeuePlanVersionAsync(PlanVersion neu, ChangeLog protokoll, CancellationToken ct = default);

    /// <summary>Speichert geänderte Dienste, Protokolleinträge und ggf. neue Ausfälle atomar.</summary>
    Task SpeichereAenderungenAsync(IEnumerable<Duty> dienste, IEnumerable<ChangeLog> protokoll, IEnumerable<Absence>? neueAbwesenheiten = null, CancellationToken ct = default);

    Task SetzeStatusAsync(int planVersionId, PlanStatus status, ChangeLog protokoll, CancellationToken ct = default);

    /// <summary>Alle nicht archivierten Planversionen ohne Dienste (welche Monate sind geplant/freigegeben).</summary>
    Task<List<PlanVersion>> GetPlanMonateAsync(CancellationToken ct = default);
}

public interface IFeiertagsZuteilungRepository
{
    Task<List<FeiertagsZuteilung>> GetImZeitraumAsync(DateOnly von, DateOnly bis, CancellationToken ct = default);

    /// <summary>Setzt oder entfernt (personId = null) die Zuteilung eines einzelnen Feiertagsdienstes.</summary>
    Task SetzeAsync(DateOnly datum, Diensttyp typ, int? personId, DateTime zeitpunkt, CancellationToken ct = default);

    /// <summary>Ersetzt die Zuteilungen der angegebenen Tage atomar.</summary>
    Task ErsetzeAsync(IReadOnlyCollection<DateOnly> tage, IEnumerable<FeiertagsZuteilung> neu, CancellationToken ct = default);
}

public interface ISaldoRepository
{
    Task<List<MonatsSaldo>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Ersetzt alle festgeschriebenen Werte eines Monats atomar.</summary>
    Task ErsetzeMonatAsync(int jahr, int monat, IEnumerable<MonatsSaldo> werte, CancellationToken ct = default);

    /// <summary>§31.3: Saldo-Überträge gelöschter Monate (höchstens einer je Person).</summary>
    Task<List<SaldoUebertrag>> GetUebertraegeAsync(CancellationToken ct = default);
}

/// <summary>Anzahl gelöschter Datensätze bei der Bereinigung alter Plandaten (§31.3).</summary>
public sealed record PlandatenLoeschung(int PlanVersionen, int Dienste, int Abwesenheiten, int Protokoll, int Feiertagszuteilungen, int MonatsSalden)
{
    public int Gesamt => PlanVersionen + Dienste + Abwesenheiten + Protokoll + Feiertagszuteilungen + MonatsSalden;
}

/// <summary>§31.3 Aufbewahrung und Löschung.</summary>
public interface IAufbewahrungRepository
{
    /// <summary>Gibt es Plandaten vor dem Stichtag?</summary>
    Task<bool> HatPlandatenVorAsync(DateOnly stichtag, CancellationToken ct = default);

    /// <summary>
    /// Schreibt die Saldo-Überträge fest (ersetzt vorhandene) und löscht in derselben Transaktion alle Planversionen, Dienste,
    /// Abwesenheiten, Protokolleinträge, Feiertagszuteilungen und Monatssalden vor dem Stichtag.
    /// </summary>
    Task<PlandatenLoeschung> LoeschePlandatenAsync(DateOnly stichtag, IReadOnlyCollection<SaldoUebertrag> uebertraege, CancellationToken ct = default);

    /// <summary>Anonymisiert eine Person (Kürzel, Name, Bemerkung) und löscht ihre Abwesenheiten, Feiertagszuteilungen, Monatssalden und Überträge.</summary>
    Task AnonymisiereAsync(int personId, string kuerzel, CancellationToken ct = default);
}

public interface IChangeLogRepository
{
    Task<List<ChangeLog>> GetAllAsync(DateTime? von = null, DateTime? bis = null, CancellationToken ct = default);
}

public interface IBenutzerRepository
{
    Task<List<Benutzer>> GetAllAsync(bool nurAktive = true, CancellationToken ct = default);
    Task<Benutzer?> GetByNameAsync(string benutzername, CancellationToken ct = default);
    Task<Benutzer?> GetAsync(int id, CancellationToken ct = default);
    Task<bool> NameExistiertAsync(string benutzername, int? ausserId = null, CancellationToken ct = default);
    Task<Benutzer> AddAsync(Benutzer benutzer, CancellationToken ct = default);
    Task UpdateAsync(Benutzer benutzer, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}

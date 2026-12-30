using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;

namespace Dienstplan.Application.Services;

/// <summary>§5 Abwesenheiten und Wünsche. Es werden keine medizinischen Angaben gespeichert.</summary>
public sealed class AbwesenheitService(IAbsenceRepository repo, IPersonRepository personen, DienstplanService dienstplan, IZeitgeber uhr)
{
    /// <param name="ehemaligeAnzeigen">§31.3: Einträge deaktivierter/ausgetretener Personen nur auf Wunsch.</param>
    public async Task<List<AbwesenheitDto>> AlleAsync(bool ehemaligeAnzeigen = true, CancellationToken ct = default)
    {
        var alle = (await personen.GetAllAsync(ct: ct)).ToDictionary(p => p.Id);
        var heute = uhr.Heute;
        return (await repo.GetAllAsync(ct))
            .Select(a => Dto(a, alle.GetValueOrDefault(a.PersonId), heute))
            .Where(a => ehemaligeAnzeigen || !a.PersonEhemalig)
            .OrderByDescending(a => a.Von)
            .ToList();
    }

    public async Task<List<AbwesenheitDto>> NaechsteAsync(DateOnly ab, int tage, CancellationToken ct = default)
    {
        var alle = (await personen.GetAllAsync(ct: ct)).ToDictionary(p => p.Id);
        return (await repo.GetImZeitraumAsync(ab, ab.AddDays(tage), ct))
            .Select(a => Dto(a, alle.GetValueOrDefault(a.PersonId), uhr.Heute))
            .Where(a => !a.PersonEhemalig)
            .OrderBy(a => a.Von)
            .ToList();
    }

    private static AbwesenheitDto Dto(Absence a, Person? p, DateOnly heute) =>
        new(a.Id, a.PersonId, p?.Kuerzel ?? "?", a.Von, a.Bis, a.Typ, a.Bemerkung, p?.IstEhemalig(heute) ?? false);

    /// <summary>
    /// Speichert die Abwesenheit. Ist sie sperrend und die Person im Zeitraum bereits eingeplant, enthält das Ergebnis
    /// die betroffenen Dienste (§31.1 Nr. 2) – die Oberfläche öffnet dafür nacheinander den Ausfall-Dialog.
    /// </summary>
    public async Task<ServiceErgebnis> SpeichernAsync(Absence abwesenheit, CancellationToken ct = default)
    {
        abwesenheit.Bemerkung = string.IsNullOrWhiteSpace(abwesenheit.Bemerkung) ? null : abwesenheit.Bemerkung.Trim();
        var fehler = abwesenheit.Validiere().ToList();
        if (await personen.GetAsync(abwesenheit.PersonId, ct) is null)
            fehler.Add("Die ausgewählte Person existiert nicht.");
        if (fehler.Count > 0)
            return ServiceErgebnis.Fehler(fehler);

        abwesenheit.Person = null;
        if (abwesenheit.Id == 0)
            await repo.AddAsync(abwesenheit, ct);
        else
            await repo.UpdateAsync(abwesenheit, ct);

        var betroffen = abwesenheit.IstSperrend
            ? await dienstplan.KonflikteDerPersonAsync(abwesenheit.PersonId, abwesenheit.Von, abwesenheit.Bis, ct)
            : [];
        return betroffen.Count == 0
            ? ServiceErgebnis.Ok("Abwesenheit gespeichert.") with { Id = abwesenheit.Id }
            : ServiceErgebnis.Ok($"Abwesenheit gespeichert. Achtung: Die Person ist im Zeitraum bereits für {Texte.Anzahl(betroffen.Count, "Dienst", "Dienste")} eingeplant.")
                with { Id = abwesenheit.Id, BetroffeneDienste = betroffen };
    }

    public async Task<ServiceErgebnis> LoeschenAsync(int id, CancellationToken ct = default)
    {
        await repo.DeleteAsync(id, ct);
        return ServiceErgebnis.Ok("Abwesenheit gelöscht.");
    }
}

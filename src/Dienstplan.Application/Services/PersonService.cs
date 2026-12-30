using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;

namespace Dienstplan.Application.Services;

/// <summary>§3 Personenverwaltung, §31.2 Name/Bemerkung/Erfahrung, §31.3 Deaktivierungsdatum.</summary>
public sealed class PersonService(IPersonRepository repo, DienstplanService dienstplan, IZeitgeber uhr)
{
    /// <summary>Wie weit in die Zukunft nach Konflikten durch Personenänderungen gesucht wird.</summary>
    private const int KonfliktHorizontTage = 400;

    public DateOnly Heute => uhr.Heute;

    public Task<List<Person>> AlleAsync(bool nurAktive = false, CancellationToken ct = default) => repo.GetAllAsync(nurAktive, ct);

    /// <summary>§31.3: Für Listen und Auswahlfelder – ehemalige (deaktivierte/ausgetretene) Personen nur auf Wunsch.</summary>
    public async Task<List<Person>> AuswahlAsync(bool ehemaligeAnzeigen = false, CancellationToken ct = default) =>
        (await repo.GetAllAsync(ct: ct)).Where(p => ehemaligeAnzeigen || !p.IstEhemalig(uhr.Heute)).ToList();

    /// <summary>
    /// Speichert die Person. Bei Deaktivierung wird das Deaktivierungsdatum gesetzt (§31.3).
    /// Künftige Dienste, die durch die Änderung eine harte Regel verletzen, werden im Ergebnis gemeldet (UI-001).
    /// </summary>
    public async Task<ServiceErgebnis> SpeichernAsync(Person person, CancellationToken ct = default)
    {
        person.Kuerzel = person.Kuerzel.Trim();
        person.Name = string.IsNullOrWhiteSpace(person.Name) ? null : person.Name.Trim();
        person.Bemerkung = string.IsNullOrWhiteSpace(person.Bemerkung) ? null : person.Bemerkung.Trim();
        var fehler = person.Validiere().ToList();
        if (fehler.Count == 0 && await repo.KuerzelExistiertAsync(person.Kuerzel, person.Id == 0 ? null : person.Id, ct))
            fehler.Add($"Das Kürzel „{person.Kuerzel}“ ist bereits vergeben.");
        if (fehler.Count > 0)
            return ServiceErgebnis.Fehler(fehler);

        var vorher = person.Id == 0 ? null : await repo.GetAsync(person.Id, ct);
        person.DeaktiviertAm = person.Aktiv ? null : vorher is { Aktiv: false, DeaktiviertAm: { } d } ? d : uhr.Heute;

        if (person.Id == 0)
            await repo.AddAsync(person, ct);
        else
            await repo.UpdateAsync(person, ct);

        var betroffen = person.Id == 0 ? [] : await dienstplan.KonflikteDerPersonAsync(person.Id, uhr.Heute, uhr.Heute.AddDays(KonfliktHorizontTage), ct);
        var text = "Person gespeichert." + (betroffen.Count == 0 ? string.Empty
            : $" Achtung: {person.Kuerzel} ist noch für {Texte.Anzahl(betroffen.Count, "künftigen Dienst", "künftige Dienste")} eingeplant, die jetzt gegen eine Regel verstoßen.");
        return ServiceErgebnis.Ok(text) with { Id = person.Id, BetroffeneDienste = betroffen };
    }

    /// <summary>Anzahl künftiger Dienste (ab heute), z. B. für die Rückfrage vor dem Deaktivieren.</summary>
    public async Task<int> KuenftigeDiensteAsync(int personId, CancellationToken ct = default) =>
        (await dienstplan.DiensteDerPersonAsync(personId, uhr.Heute, uhr.Heute.AddDays(KonfliktHorizontTage), ct)).Count;

    public async Task<ServiceErgebnis> DeaktivierenAsync(int id, CancellationToken ct = default)
    {
        var person = await repo.GetAsync(id, ct);
        if (person is null)
            return ServiceErgebnis.Fehler("Person nicht gefunden.");
        person.Aktiv = false;
        person.DeaktiviertAm ??= uhr.Heute;
        await repo.UpdateAsync(person, ct);
        var betroffen = await dienstplan.KonflikteDerPersonAsync(id, uhr.Heute, uhr.Heute.AddDays(KonfliktHorizontTage), ct);
        return ServiceErgebnis.Ok($"{person.Kuerzel} wurde deaktiviert und wird bei zukünftigen Planungen nicht berücksichtigt.") with { BetroffeneDienste = betroffen };
    }

    /// <summary>Löscht eine Person physisch nur, wenn keine Dienste existieren; sonst wird sie deaktiviert.</summary>
    public async Task<ServiceErgebnis> LoeschenAsync(int id, CancellationToken ct = default)
    {
        var person = await repo.GetAsync(id, ct);
        if (person is null)
            return ServiceErgebnis.Fehler("Person nicht gefunden.");

        if (await repo.HatDiensteAsync(id, ct))
        {
            var r = await DeaktivierenAsync(id, ct);
            return ServiceErgebnis.Ok($"{person.Kuerzel} hat bereits Dienste und kann nicht gelöscht werden. " + r.Text) with { BetroffeneDienste = r.BetroffeneDienste };
        }

        await repo.DeleteAsync(id, ct);
        return ServiceErgebnis.Ok($"{person.Kuerzel} wurde gelöscht.");
    }
}

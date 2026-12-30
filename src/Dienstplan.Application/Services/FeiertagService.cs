using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Rules;

namespace Dienstplan.Application.Services;

/// <summary>§6 Manuelle Feiertagsverwaltung.</summary>
public sealed class FeiertagService(IHolidayRepository repo)
{
    public async Task<List<Holiday>> AlleAsync(CancellationToken ct = default) =>
        (await repo.GetAllAsync(ct)).OrderBy(f => f.Datum).ToList();

    public async Task<ServiceErgebnis> SpeichernAsync(Holiday feiertag, CancellationToken ct = default)
    {
        feiertag.Bezeichnung = feiertag.Bezeichnung.Trim();
        if (string.IsNullOrWhiteSpace(feiertag.Bezeichnung))
            return ServiceErgebnis.Fehler("Die Bezeichnung darf nicht leer sein.");
        if (await repo.DatumExistiertAsync(feiertag.Datum, feiertag.Id == 0 ? null : feiertag.Id, ct))
            return ServiceErgebnis.Fehler($"Für den {feiertag.Datum:dd.MM.yyyy} ist bereits ein Feiertag erfasst.");

        if (feiertag.Id == 0)
            await repo.AddAsync(feiertag, ct);
        else
            await repo.UpdateAsync(feiertag, ct);
        return ServiceErgebnis.Ok("Feiertag gespeichert.");
    }

    /// <summary>Übernimmt fehlende gesetzliche Feiertage Baden-Württemberg für ein Jahr (vorhandene Tage bleiben unverändert).</summary>
    public async Task<ServiceErgebnis> BadenWuerttembergUebernehmenAsync(int jahr, CancellationToken ct = default)
    {
        var vorhanden = (await repo.GetImZeitraumAsync(new DateOnly(jahr, 1, 1), new DateOnly(jahr, 12, 31), ct)).Select(f => f.Datum).ToHashSet();
        var neu = 0;
        foreach (var (datum, name) in FeiertagsKalender.BadenWuerttemberg(jahr).Where(f => !vorhanden.Contains(f.Datum)))
        {
            await repo.AddAsync(new Holiday { Datum = datum, Bezeichnung = name, Aktiv = true }, ct);
            neu++;
        }
        return ServiceErgebnis.Ok(neu == 0
            ? $"Alle Feiertage Baden-Württemberg {jahr} sind bereits erfasst."
            : $"{neu} Feiertage Baden-Württemberg {jahr} übernommen.");
    }

    /// <summary>Beim Start: Jahre ganz ohne Feiertage automatisch mit Baden-Württemberg befüllen.</summary>
    public async Task StandardFeiertageSicherstellenAsync(IEnumerable<int> jahre, CancellationToken ct = default)
    {
        foreach (var jahr in jahre)
            if ((await repo.GetImZeitraumAsync(new DateOnly(jahr, 1, 1), new DateOnly(jahr, 12, 31), ct)).Count == 0)
                await BadenWuerttembergUebernehmenAsync(jahr, ct);
    }

    public async Task<ServiceErgebnis> LoeschenAsync(int id, CancellationToken ct = default)
    {
        await repo.DeleteAsync(id, ct);
        return ServiceErgebnis.Ok("Feiertag gelöscht.");
    }
}

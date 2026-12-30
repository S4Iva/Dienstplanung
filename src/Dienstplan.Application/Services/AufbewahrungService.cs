using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;

namespace Dienstplan.Application.Services;

public sealed record AufbewahrungsBericht(DateOnly Stichtag, PlandatenLoeschung Plandaten, int PersonenGeloescht, int PersonenAnonymisiert)
{
    public bool EtwasGeaendert => Plandaten.Gesamt > 0 || PersonenGeloescht > 0 || PersonenAnonymisiert > 0;

    public string Text => !EtwasGeaendert
        ? "Keine Daten nach Ablauf der Aufbewahrungsfrist."
        : $"Aufbewahrungsfrist: Plandaten vor dem {Stichtag:dd.MM.yyyy} gelöscht ({Plandaten.Dienste} Dienste, {Plandaten.Abwesenheiten} Abwesenheiten, "
          + $"{Plandaten.Protokoll} Protokolleinträge), {PersonenGeloescht} ehemalige Personen gelöscht, {PersonenAnonymisiert} anonymisiert.";
}

/// <summary>
/// §31.3 Aufbewahrung und Löschung (Datenminimierung), ausgeführt beim Programmstart nach der automatischen Sicherung.
/// Plandaten bleiben rückwirkend 2 Kalenderjahre erhalten; Personen werden 1 Jahr nach Deaktivierung bzw. Austritt
/// gelöscht oder – solange noch Dienste aufbewahrt werden – anonymisiert. Der Dienstsaldo ändert sich dadurch nicht.
/// </summary>
public sealed class AufbewahrungService(IAufbewahrungRepository repo, IPersonRepository personen, SaldoService saldo, IZeitgeber uhr)
{
    public const int JahrePlandaten = 2;
    public const int JahrePerson = 1;

    /// <summary>Erster aufbewahrter Tag: 1. Januar vor zwei Kalenderjahren (am 30.12.2026 → 01.01.2024).</summary>
    public static DateOnly Stichtag(DateOnly heute) => new(heute.Year - JahrePlandaten, 1, 1);

    public async Task<AufbewahrungsBericht> BereinigenAsync(CancellationToken ct = default)
    {
        var heute = uhr.Heute;
        var stichtag = Stichtag(heute);
        var plandaten = new PlandatenLoeschung(0, 0, 0, 0, 0, 0);

        if (await repo.HatPlandatenVorAsync(stichtag, ct))
        {
            // Saldo ohne Rücksetzung (§26.3): kumulierten Stand aller zu löschenden Monate vorher festschreiben.
            var stand = await saldo.VortragAsync(stichtag.Year, stichtag.Month, ct);
            var uebertraege = stand
                .Where(kv => kv.Value.Soll != 0 || kv.Value.Dienste != 0)
                .Select(kv => new SaldoUebertrag
                {
                    PersonId = kv.Key,
                    BisSchluessel = stichtag.Year * 12 + stichtag.Month,
                    Soll = kv.Value.Soll,
                    Dienste = kv.Value.Dienste,
                    FestgeschriebenAm = uhr.Jetzt,
                })
                .ToList();
            plandaten = await repo.LoeschePlandatenAsync(stichtag, uebertraege, ct);
        }

        var geloescht = 0;
        var anonymisiert = 0;
        foreach (var p in await personen.GetAllAsync(ct: ct))
        {
            if (p.IstAnonymisiert || p.LoeschbarAb is not { } ab || ab > heute)
                continue;

            if (await personen.HatDiensteAsync(p.Id, ct))
            {
                await repo.AnonymisiereAsync(p.Id, Person.AnonymPraefix + p.Id, ct);
                anonymisiert++;
            }
            else
            {
                await personen.DeleteAsync(p.Id, ct);
                geloescht++;
            }
        }

        return new AufbewahrungsBericht(stichtag, plandaten, geloescht, anonymisiert);
    }
}

using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;

namespace Dienstplan.Infrastructure.Persistence;

/// <param name="Gesichert">Pfad der automatischen Sicherung oder null (neue Datenbank bzw. Fehler).</param>
public sealed record StartBericht(bool NeueDatenbank, string? Gesichert, AufbewahrungsBericht? Aufbewahrung, IReadOnlyList<Exception> Fehler);

/// <summary>
/// Ablauf beim Programmstart: Datenbank migrieren → automatische Sicherung (nur bei bereits vorhandener Datenbank, UI-036)
/// → Aufbewahrung/Löschung (§31.3, nur nach erfolgreicher Sicherung) → Standard-Feiertage.
/// </summary>
public sealed class ProgrammStart(
    DatenbankInitialisierer initialisierer, IBackupService backup, AufbewahrungService aufbewahrung, FeiertagService feiertage, IZeitgeber uhr)
{
    public const int SicherungenBehalten = 20;

    public async Task<StartBericht> AusfuehrenAsync(CancellationToken ct = default)
    {
        var fehler = new List<Exception>();
        var vorhanden = File.Exists(backup.DatenbankPfad);
        await initialisierer.InitialisiereAsync(ct);

        string? gesichert = null;
        if (vorhanden)
        {
            try
            {
                gesichert = await backup.SichernAsync(ct: ct);
                backup.AlteSicherungenBereinigen(SicherungenBehalten);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException)
            {
                fehler.Add(ex);
            }
        }

        AufbewahrungsBericht? bericht = null;
        if (gesichert is not null)
            bericht = await aufbewahrung.BereinigenAsync(ct);

        await feiertage.StandardFeiertageSicherstellenAsync([uhr.Heute.Year, uhr.Heute.Year + 1], ct);
        return new StartBericht(!vorhanden, gesichert, bericht, fehler);
    }
}

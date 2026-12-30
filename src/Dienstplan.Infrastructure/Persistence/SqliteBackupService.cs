using Dienstplan.Application.Interfaces;
using Microsoft.Data.Sqlite;

namespace Dienstplan.Infrastructure.Persistence;

/// <summary>Datensicherung über die SQLite-Online-Backup-API (konsistent auch bei geöffneter Datenbank).</summary>
public sealed class SqliteBackupService(DatenbankOptionen optionen) : IBackupService
{
    public string DatenbankPfad => optionen.DatenbankPfad;
    public string SicherungsVerzeichnis => optionen.SicherungsVerzeichnis;

    public async Task<string> SichernAsync(string? zielPfad = null, CancellationToken ct = default)
    {
        zielPfad ??= Path.Combine(SicherungsVerzeichnis, $"dienstplan_{DateTime.Now:yyyyMMdd_HHmmss_fff}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(zielPfad))!);
        if (File.Exists(zielPfad))
            File.Delete(zielPfad);

        await using var quelle = new SqliteConnection(optionen.ConnectionString);
        await using var ziel = new SqliteConnection($"Data Source={zielPfad};Pooling=False");
        await quelle.OpenAsync(ct);
        await ziel.OpenAsync(ct);
        quelle.BackupDatabase(ziel);
        return zielPfad;
    }

    public async Task WiederherstellenAsync(string quellPfad, CancellationToken ct = default)
    {
        if (!File.Exists(quellPfad))
            throw new FileNotFoundException("Die Sicherungsdatei wurde nicht gefunden.", quellPfad);

        await using (var pruefung = new SqliteConnection($"Data Source={quellPfad};Mode=ReadOnly;Pooling=False"))
        {
            await pruefung.OpenAsync(ct);
            await using var cmd = pruefung.CreateCommand();
            cmd.CommandText = "SELECT count(*) FROM sqlite_master WHERE type='table' AND name='Duty'";
            if (Convert.ToInt64(await cmd.ExecuteScalarAsync(ct)) == 0)
                throw new InvalidOperationException("Die Datei ist keine gültige Dienstplan-Sicherung.");
        }

        // Vor dem Überschreiben eine Sicherheitskopie des aktuellen Stands anlegen.
        if (File.Exists(DatenbankPfad))
            await SichernAsync(Path.Combine(SicherungsVerzeichnis, $"vor_wiederherstellung_{DateTime.Now:yyyyMMdd_HHmmss_fff}.db"), ct);

        SqliteConnection.ClearAllPools();
        await using var quelle = new SqliteConnection($"Data Source={quellPfad};Mode=ReadOnly;Pooling=False");
        await using var ziel = new SqliteConnection(optionen.ConnectionString);
        await quelle.OpenAsync(ct);
        await ziel.OpenAsync(ct);
        quelle.BackupDatabase(ziel);
        SqliteConnection.ClearAllPools();
    }

    public IReadOnlyList<string> VorhandeneSicherungen() =>
        Directory.Exists(SicherungsVerzeichnis)
            ? Directory.GetFiles(SicherungsVerzeichnis, "*.db").OrderByDescending(File.GetLastWriteTimeUtc).ToList()
            : [];

    public void AlteSicherungenBereinigen(int behalten)
    {
        foreach (var datei in VorhandeneSicherungen().Where(p => Path.GetFileName(p).StartsWith("dienstplan_", StringComparison.Ordinal)).Skip(behalten))
            File.Delete(datei);
    }
}

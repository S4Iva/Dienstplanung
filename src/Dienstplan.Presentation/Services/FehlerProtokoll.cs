namespace Dienstplan.WPF.Services;

/// <summary>Schreibt unerwartete Fehler in eine lokale Logdatei (Pfad wird beim Programmstart gesetzt).</summary>
public static class FehlerProtokoll
{
    public static string? AktiverBenutzer { get; set; }

    public static string Pfad { get; set; } = Path.Combine(
        Environment.GetEnvironmentVariable("DIENSTPLAN_DATEN") is { Length: > 0 } eigen
            ? eigen
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dienstplan"),
        "fehler.log");

    public static void Schreibe(Exception? ex)
    {
        if (ex is null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Pfad)!);
            var benutzer = string.IsNullOrWhiteSpace(AktiverBenutzer) ? "nicht angemeldet" : AktiverBenutzer;
            File.AppendAllText(Pfad, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Benutzer={benutzer} {ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Protokollierung darf die Anwendung nicht beenden.
        }
    }
}

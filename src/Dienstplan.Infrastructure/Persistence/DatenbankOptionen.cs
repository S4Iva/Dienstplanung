namespace Dienstplan.Infrastructure.Persistence;

public sealed record DatenbankOptionen(string DatenbankPfad, string SicherungsVerzeichnis)
{
    public const string UmgebungsVariable = "DIENSTPLAN_DATEN";

    /// <summary>Standard: %LOCALAPPDATA%\Dienstplan. Überschreibbar über die Umgebungsvariable DIENSTPLAN_DATEN.</summary>
    public static DatenbankOptionen Standard()
    {
        var basis = Environment.GetEnvironmentVariable(UmgebungsVariable) is { Length: > 0 } eigen
            ? eigen
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dienstplan");
        return new DatenbankOptionen(Path.Combine(basis, "dienstplan.db"), Path.Combine(basis, "Sicherungen"));
    }

    public string ConnectionString => $"Data Source={DatenbankPfad};Foreign Keys=True";
}

using Dienstplan.Application.DTOs;
using Dienstplan.Planning.Fairness;

namespace Dienstplan.Application.Interfaces;

public interface IBackupService
{
    string DatenbankPfad { get; }
    string SicherungsVerzeichnis { get; }
    Task<string> SichernAsync(string? zielPfad = null, CancellationToken ct = default);
    Task WiederherstellenAsync(string quellPfad, CancellationToken ct = default);
    IReadOnlyList<string> VorhandeneSicherungen();
    void AlteSicherungenBereinigen(int behalten);
}

public interface IExcelExportService
{
    void ExportiereMonatsplan(MonatsplanDto plan, string pfad);

    void ExportiereJahr(int jahr, IReadOnlyList<MonatsplanDto> monate, IReadOnlyList<PersonJahresStatistik> statistik, IReadOnlyList<FeiertagsDienstDto> feiertagsDienste,
        IReadOnlyList<SaldoZeileDto> saldo, string pfad);
}

public interface IZeitgeber
{
    DateTime Jetzt { get; }
    DateOnly Heute => DateOnly.FromDateTime(Jetzt);
}

public sealed class SystemZeitgeber : IZeitgeber
{
    public DateTime Jetzt => DateTime.Now;
}

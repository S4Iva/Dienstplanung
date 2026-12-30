using ClosedXML.Excel;
using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Integration;

public class SicherungUndExportTests : IAsyncLifetime
{
    private readonly TestUmgebung _u = new();
    public Task InitializeAsync() => _u.InitializeAsync();
    public Task DisposeAsync() => _u.DisposeAsync();

    [Fact]
    public async Task SicherungUndWiederherstellungStellenDatenbestandWiederHer()
    {
        await _u.LegeTeamAnAsync(3);
        var backup = _u.Get<IBackupService>();
        var datei = await backup.SichernAsync();
        Assert.True(File.Exists(datei));

        await _u.Personen.SpeichernAsync(new Person { Kuerzel = "NACHHER", KannGyn = true, PensumProzent = 100 });
        Assert.Equal(4, (await _u.Personen.AlleAsync()).Count);

        await backup.WiederherstellenAsync(datei);
        Assert.Equal(3, (await _u.Personen.AlleAsync()).Count);
        Assert.Contains(backup.VorhandeneSicherungen(), p => Path.GetFileName(p).StartsWith("vor_wiederherstellung_"));
    }

    [Fact]
    public async Task UngueltigeSicherungWirdAbgelehnt()
    {
        var datei = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.db");
        await File.WriteAllTextAsync(datei, "");
        try
        {
            await Assert.ThrowsAnyAsync<Exception>(() => _u.Get<IBackupService>().WiederherstellenAsync(datei));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            File.Delete(datei);
        }
    }

    [Fact]
    public async Task ExcelExportEnthaeltAlleBlaetterUndMarkierungen()
    {
        await _u.LegeTeamAnAsync(10, i => P(0, gh: i <= 5));
        await _u.Get<FeiertagService>().SpeichernAsync(new Holiday { Datum = D(2027, 3, 29), Bezeichnung = "Ostermontag" });
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);

        var pfad = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
        try
        {
            await _u.Get<AuswertungService>().ExportiereJahrAsync(2027, pfad);
            using var wb = new XLWorkbook(pfad);
            foreach (var blatt in new[] { "Jahresübersicht", "Personenstatistik", "Wochenendstatistik", "Feiertagsstatistik", "März 2027" })
                Assert.True(wb.Worksheets.Contains(blatt), blatt);

            var maerz = wb.Worksheet("März 2027");
            var werte = maerz.RangeUsed()!.CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Contains("OFFEN", werte);
            Assert.Contains("Ostermontag", werte);

            var monat = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.xlsx");
            await _u.Get<AuswertungService>().ExportiereMonatAsync(2027, 3, monat);
            Assert.True(new FileInfo(monat).Length > 0);
            File.Delete(monat);
        }
        finally
        {
            File.Delete(pfad);
        }
    }

    [Fact]
    public async Task DashboardUndStatistikLiefernDaten()
    {
        await _u.LegeTeamAnAsync(16);
        await _u.Dienstplan.GeneriereAsync(2027, 3, seed: 1);
        _u.Zeit.Jetzt = new DateTime(2027, 2, 20, 8, 0, 0);
        var dashboard = await _u.Get<AuswertungService>().DashboardAsync();
        Assert.Equal(3, dashboard.Folgemonat.Monat);
        Assert.True(dashboard.Folgemonat.Vorhanden);
        Assert.Equal(16, dashboard.Wochenendverteilung.Count);

        // UI-014: die nächsten 14 Tage monatsübergreifend (20.02.–05.03.).
        Assert.Equal(14, dashboard.NaechsteTage.Count);
        Assert.Equal(new DateOnly(2027, 2, 20), dashboard.NaechsteTage[0].Datum);
        Assert.Equal(new DateOnly(2027, 3, 5), dashboard.NaechsteTage[^1].Datum);

        var statistik = await _u.Get<AuswertungService>().JahresstatistikAsync(2027);
        Assert.Equal(62, statistik.Sum(s => s.Gesamt) + dashboard.Folgemonat.OffeneDienste);

        var protokoll = await _u.Get<AuswertungService>().ProtokollAsync();
        Assert.Contains(protokoll, p => p.Aktion == Domain.Enums.AenderungsAktion.Generiert);
    }
}

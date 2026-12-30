using Dienstplan.Application;
using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Infrastructure;
using Dienstplan.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dienstplan.Tests.Integration;

/// <summary>Echte SQLite-Datenbank in einem temporären Verzeichnis inkl. Migrationen.</summary>
public sealed class TestUmgebung : IAsyncLifetime
{
    public sealed class FesteZeit : IZeitgeber
    {
        public DateTime Jetzt { get; set; } = new(2026, 11, 1, 8, 0, 0);
    }

    private readonly string _verzeichnis = Path.Combine(Path.GetTempPath(), "dienstplan-tests", Guid.NewGuid().ToString("N"));
    public ServiceProvider Services { get; private set; } = null!;
    public FesteZeit Zeit { get; } = new();
    public DatenbankOptionen Optionen { get; private set; } = null!;

    public T Get<T>() where T : notnull => Services.GetRequiredService<T>();
    public DienstplanService Dienstplan => Get<DienstplanService>();
    public PersonService Personen => Get<PersonService>();

    public DienstplanDbContext NeuerDbContext() => Get<IDbContextFactory<DienstplanDbContext>>().CreateDbContext();

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(_verzeichnis);
        Optionen = new DatenbankOptionen(Path.Combine(_verzeichnis, "test.db"), Path.Combine(_verzeichnis, "Sicherungen"));
        var services = new ServiceCollection();
        services.AddSingleton<IZeitgeber>(Zeit);
        services.AddDienstplanApplication();
        services.AddDienstplanInfrastructure(Optionen);
        Services = services.BuildServiceProvider();
        await Get<DatenbankInitialisierer>().InitialisiereAsync();
    }

    public async Task<List<Person>> LegeTeamAnAsync(int anzahl, Func<int, Person>? fabrik = null)
    {
        for (var i = 1; i <= anzahl; i++)
        {
            var p = fabrik?.Invoke(i) ?? Hilfen.TestDaten.P(0);
            p.Id = 0;
            p.Kuerzel = $"K{i:00}";
            var r = await Personen.SpeichernAsync(p);
            Assert.True(r.Erfolg, r.Text);
        }
        return await Personen.AlleAsync();
    }

    public async Task DisposeAsync()
    {
        await Services.DisposeAsync();
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_verzeichnis, recursive: true); } catch (IOException) { }
    }
}

using Microsoft.EntityFrameworkCore;

namespace Dienstplan.Infrastructure.Persistence;

/// <summary>Erstellt bzw. migriert die Datenbank beim Programmstart.</summary>
public sealed class DatenbankInitialisierer(IDbContextFactory<DienstplanDbContext> factory)
{
    public async Task InitialisiereAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Database.MigrateAsync(ct);
    }
}

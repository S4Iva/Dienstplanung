using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Dienstplan.Infrastructure.Persistence;

namespace Dienstplan.Tests.Integration;

public class MigrationsTests
{
    [Fact]
    public async Task ErfahrungAufbewahrungMigriertDienstjahreZuHaekchen()
    {
        var pfad = Path.Combine(Path.GetTempPath(), $"dienstplan-migration-{Guid.NewGuid():N}.db");
        try
        {
            var optionen = new DbContextOptionsBuilder<DienstplanDbContext>()
                .UseSqlite($"Data Source={pfad};Foreign Keys=True")
                .Options;

            await using (var db = new DienstplanDbContext(optionen))
            {
                await db.Database.MigrateAsync("20261229202934_AbwesenheitstypenFzaFortbildung");

                await db.Database.ExecuteSqlRawAsync(
                    """
                    INSERT INTO "Person"
                        ("Id","Kuerzel","PensumProzent","KannGyn","KannGeburtshilfe",
                         "DienstjahreGyn","DienstjahreGeburtshilfe","Aktiv")
                    VALUES
                        (1,'ALT1',100,1,1,5,1,1),
                        (2,'ALT2',50,1,0,1,0,0);
                    """);
            }

            await using (var db = new DienstplanDbContext(optionen))
                await db.Database.MigrateAsync();

            await using var conn = new SqliteConnection($"Data Source={pfad};Foreign Keys=True");
            await conn.OpenAsync();

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    """
                    SELECT "Kuerzel","ErfahrenGyn","ErfahrenGeburtshilfe","Aktiv","Name","Bemerkung","DeaktiviertAm"
                    FROM "Person"
                    ORDER BY "Id";
                    """;
                await using var r = await cmd.ExecuteReaderAsync();
                Assert.True(await r.ReadAsync());
                Assert.Equal("ALT1", r.GetString(0));
                Assert.Equal(1, r.GetInt32(1));
                Assert.Equal(0, r.GetInt32(2));
                Assert.Equal(1, r.GetInt32(3));
                Assert.True(await r.ReadAsync());
                Assert.Equal("ALT2", r.GetString(0));
                Assert.Equal(0, r.GetInt32(1));
                Assert.Equal(0, r.GetInt32(2));
                Assert.Equal(0, r.GetInt32(3));
                Assert.True(r.IsDBNull(4));
                Assert.True(r.IsDBNull(5));
                Assert.False(r.IsDBNull(6));
            }

            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info('Person');";
                await using var r = await cmd.ExecuteReaderAsync();
                var spalten = new List<string>();
                while (await r.ReadAsync())
                    spalten.Add(r.GetString(1));

                Assert.Contains("ErfahrenGyn", spalten);
                Assert.Contains("ErfahrenGeburtshilfe", spalten);
                Assert.Contains("Name", spalten);
                Assert.Contains("Bemerkung", spalten);
                Assert.Contains("DeaktiviertAm", spalten);
                Assert.DoesNotContain("DienstjahreGyn", spalten);
                Assert.DoesNotContain("DienstjahreGeburtshilfe", spalten);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(pfad))
                File.Delete(pfad);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Dienstplan.Infrastructure.Persistence;

/// <summary>Nur für <c>dotnet ef migrations</c>.</summary>
public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<DienstplanDbContext>
{
    public DienstplanDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DienstplanDbContext>().UseSqlite("Data Source=design.db").Options);
}

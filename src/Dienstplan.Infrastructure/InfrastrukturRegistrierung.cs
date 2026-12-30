using Dienstplan.Application.Interfaces;
using Dienstplan.Infrastructure.Export;
using Dienstplan.Infrastructure.Persistence;
using Dienstplan.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dienstplan.Infrastructure;

public static class InfrastrukturRegistrierung
{
    public static IServiceCollection AddDienstplanInfrastructure(this IServiceCollection services, DatenbankOptionen optionen)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(optionen.DatenbankPfad))!);
        services.AddSingleton(optionen);
        services.AddDbContextFactory<DienstplanDbContext>(o => o.UseSqlite(optionen.ConnectionString));
        services.AddSingleton<DatenbankInitialisierer>();
        services.AddSingleton<IPersonRepository, PersonRepository>();
        services.AddSingleton<IAbsenceRepository, AbsenceRepository>();
        services.AddSingleton<IHolidayRepository, HolidayRepository>();
        services.AddSingleton<IPlanRepository, PlanRepository>();
        services.AddSingleton<IChangeLogRepository, ChangeLogRepository>();
        services.AddSingleton<IBenutzerRepository, BenutzerRepository>();
        services.AddSingleton<ISaldoRepository, SaldoRepository>();
        services.AddSingleton<IFeiertagsZuteilungRepository, FeiertagsZuteilungRepository>();
        services.AddSingleton<IAufbewahrungRepository, AufbewahrungRepository>();
        services.AddTransient<ProgrammStart>();
        services.AddSingleton<IBackupService, SqliteBackupService>();
        services.AddSingleton<IExcelExportService, ClosedXmlExportService>();
        return services;
    }
}

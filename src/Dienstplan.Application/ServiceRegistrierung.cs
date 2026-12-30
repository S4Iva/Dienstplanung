using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Planning.Planner;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dienstplan.Application;

public static class ServiceRegistrierung
{
    public static IServiceCollection AddDienstplanApplication(this IServiceCollection services)
    {
        services.TryAddSingleton<IZeitgeber, SystemZeitgeber>();
        services.TryAddSingleton<AktuelleSitzung>();
        services.AddSingleton(_ => new MonatsPlaner());
        services.AddTransient<SaldoService>();
        services.AddTransient<FeiertagsVerteilungService>();
        services.AddTransient<KontextLader>();
        services.AddTransient<PersonService>();
        services.AddTransient<AbwesenheitService>();
        services.AddTransient<FeiertagService>();
        services.AddTransient<DienstplanService>();
        services.AddTransient<AuswertungService>();
        services.AddTransient<AufbewahrungService>();
        services.AddTransient<BenutzerService>();
        return services;
    }
}

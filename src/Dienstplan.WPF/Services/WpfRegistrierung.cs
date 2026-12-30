using Dienstplan.WPF.ViewModels;
using Dienstplan.WPF.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Dienstplan.WPF.Services;

public static class WpfRegistrierung
{
    public static IServiceCollection AddWpfOberflaeche(this IServiceCollection services)
    {
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<Navigator>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<MonatsplanungViewModel>();
        services.AddSingleton<KalenderViewModel>();
        services.AddSingleton<PersonenViewModel>();
        services.AddSingleton<AbwesenheitenViewModel>();
        services.AddSingleton<FeiertageViewModel>();
        services.AddSingleton<DienstsaldoViewModel>();
        services.AddSingleton<JahresstatistikViewModel>();
        services.AddSingleton<ProtokollViewModel>();
        services.AddSingleton<EinstellungenViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<LoginWindow>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        return services;
    }
}

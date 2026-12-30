using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Dienstplan.Application;
using Dienstplan.Infrastructure;
using Dienstplan.Infrastructure.Persistence;
using Dienstplan.WPF.Services;
using Dienstplan.Application.Services;
using Dienstplan.WPF.ViewModels;
using Dienstplan.WPF.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Dienstplan.WPF;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _services;

    public static IServiceProvider Services => ((App)Current)._services ?? throw new InvalidOperationException("Dienste nicht initialisiert.");

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var kultur = CultureInfo.GetCultureInfo("de-DE");
        CultureInfo.DefaultThreadCurrentCulture = kultur;
        CultureInfo.DefaultThreadCurrentUICulture = kultur;
        Thread.CurrentThread.CurrentCulture = kultur;
        Thread.CurrentThread.CurrentUICulture = kultur;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(kultur.IetfLanguageTag)));

        DispatcherUnhandledException += BeiUnbehandelterAusnahme;
        AppDomain.CurrentDomain.UnhandledException += (_, a) => FehlerProtokoll.Schreibe(a.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, a) => { FehlerProtokoll.Schreibe(a.Exception); a.SetObserved(); };

        try
        {
            var optionen = DatenbankOptionen.Standard();
            FehlerProtokoll.Pfad = Path.Combine(Path.GetDirectoryName(optionen.DatenbankPfad)!, "fehler.log");
            var services = new ServiceCollection();
            services.AddDienstplanApplication();
            services.AddDienstplanInfrastructure(optionen);
            services.AddWpfOberflaeche();
            _services = services.BuildServiceProvider();

            // Migration → Sicherung (nur bestehende DB) → Aufbewahrung/Löschung (§31.3) → Standard-Feiertage.
            var start = await _services.GetRequiredService<ProgrammStart>().AusfuehrenAsync();
            foreach (var f in start.Fehler)
                FehlerProtokoll.Schreibe(f);

            var benutzerService = _services.GetRequiredService<BenutzerService>();
            await benutzerService.InitialisiereAsync();

            var login = _services.GetRequiredService<LoginWindow>();
            if (login.ShowDialog() != true)
            {
                Shutdown(0);
                return;
            }
            FehlerProtokoll.AktiverBenutzer = _services.GetRequiredService<AktuelleSitzung>().AktuellerBenutzer?.Benutzername;

            var fenster = _services.GetRequiredService<MainWindow>();
            MainWindow = fenster;
            fenster.Show();
            var navigator = _services.GetRequiredService<Navigator>();
            navigator.AbmeldenAngefordert += () =>
            {
                FehlerProtokoll.AktiverBenutzer = null;
                fenster.Hide();
                var login = _services!.GetRequiredService<LoginWindow>();
                if (login.ShowDialog() == true)
                {
                    FehlerProtokoll.AktiverBenutzer = _services.GetRequiredService<AktuelleSitzung>().AktuellerBenutzer?.Benutzername;
                    if (fenster.DataContext is MainViewModel vm)
                        vm.AktualisiereSeiten(_services.GetRequiredService<AktuelleSitzung>());
                    fenster.Show();
                }
                else
                    Shutdown(0);
            };
            if (start.Aufbewahrung is { EtwasGeaendert: true } a)
                _services.GetRequiredService<DashboardViewModel>().Melde(a.Text, MeldungsArt.Hinweis);
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            MessageBox.Show($"Die Anwendung konnte nicht gestartet werden:\n\n{ex.Message}", "Dienstplan – Startfehler", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private void BeiUnbehandelterAusnahme(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        FehlerProtokoll.Schreibe(e.Exception);
        MessageBox.Show($"Ein unerwarteter Fehler ist aufgetreten:\n\n{e.Exception.Message}\n\nDetails wurden im Fehlerprotokoll gespeichert.",
            "Dienstplan – Fehler", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}

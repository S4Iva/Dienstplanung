using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.Services;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly MonatsplanungViewModel _monatsplanung;
    private readonly KalenderViewModel _kalender;
    private readonly PersonenViewModel _personen;
    private readonly AbwesenheitenViewModel _abwesenheiten;
    private readonly FeiertageViewModel _feiertage;
    private readonly DienstsaldoViewModel _saldo;
    private readonly JahresstatistikViewModel _statistik;
    private readonly ProtokollViewModel _protokoll;
    private readonly EinstellungenViewModel _einstellungen;
    private readonly Navigator _navigator;
    private AktuelleSitzung _sitzung;

    public MainViewModel(
        DashboardViewModel dashboard, MonatsplanungViewModel monatsplanung, KalenderViewModel kalender, PersonenViewModel personen,
        AbwesenheitenViewModel abwesenheiten, FeiertageViewModel feiertage, DienstsaldoViewModel saldo, JahresstatistikViewModel statistik,
        ProtokollViewModel protokoll, EinstellungenViewModel einstellungen, Navigator navigator, AktuelleSitzung sitzung)
    {
        _dashboard = dashboard; _monatsplanung = monatsplanung; _kalender = kalender; _personen = personen;
        _abwesenheiten = abwesenheiten; _feiertage = feiertage; _saldo = saldo; _statistik = statistik;
        _protokoll = protokoll; _einstellungen = einstellungen;
        _navigator = navigator;
        _sitzung = sitzung;
        AktualisiereSeiten(sitzung);
        AktuelleSeite = dashboard;
        navigator.Angefordert += Navigiere;
        navigator.DatenErsetzt += meldung =>
        {
            foreach (var s in Seiten) s.Zuruecksetzen();
            Navigiere(typeof(DashboardViewModel), s => s.Melde(meldung));
        };
    }

    public ObservableCollection<SeitenViewModel> Seiten { get; } = [];

    public string AngemeldetAls => _sitzung.AktuellerBenutzer is { } b
        ? $"Angemeldet: {b.Benutzername}"
        : "Nicht angemeldet";
    public string AngemeldeteRolle => _sitzung.AktuellerBenutzer?.Rolle switch
    {
        Dienstplan.Domain.Enums.BenutzerRolle.Admin => "Administrator",
        Dienstplan.Domain.Enums.BenutzerRolle.Planer => "Dienstplan-Bearbeiter",
        _ => string.Empty,
    };

    [RelayCommand]
    private void Abmelden() => _navigator.Abmelden();

    public void AktualisiereSeiten(AktuelleSitzung sitzung)
    {
        _sitzung = sitzung;
        OnPropertyChanged(nameof(AngemeldetAls));
        OnPropertyChanged(nameof(AngemeldeteRolle));
        Seiten.Clear();
        var liste = sitzung.IstAdmin
            ? new SeitenViewModel[] { _dashboard, _monatsplanung, _kalender, _personen, _abwesenheiten, _feiertage, _saldo, _statistik, _protokoll, _einstellungen }
            : new SeitenViewModel[] { _dashboard, _monatsplanung, _kalender, _saldo, _statistik, _protokoll };
        foreach (var seite in liste)
            Seiten.Add(seite);
        AktuelleSeite = _dashboard;
    }

    [ObservableProperty]
    private SeitenViewModel? _aktuelleSeite;

    private bool _navigiertGerade;

    partial void OnAktuelleSeiteChanged(SeitenViewModel? value)
    {
        if (!_navigiertGerade)
            _ = value?.LadenAsync();
    }

    private void Navigiere(Type typ, Action<SeitenViewModel>? vorbereiten)
    {
        var seite = Seiten.FirstOrDefault(s => s.GetType() == typ);
        if (seite is null) return;
        vorbereiten?.Invoke(seite);
        _navigiertGerade = true;
        try
        {
            AktuelleSeite = seite;
        }
        finally
        {
            _navigiertGerade = false;
        }
        _ = seite.LadenAsync();
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

/// <summary>§26.9 Transparenz: fairer Anteil, Dienste und Saldo je Person – standardmäßig kompakt (UI-004).</summary>
public partial class DienstsaldoViewModel(SaldoService saldo, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Dienstsaldo";
    public override string Symbol => "\uE8EF";

    [ObservableProperty]
    private int _jahr = DateTime.Today.Year;

    [ObservableProperty]
    private int _monat = DateTime.Today.Month;

    [ObservableProperty]
    private SaldoZeileDto? _ausgewaehlt;

    [ObservableProperty]
    private bool _detailsAnzeigen;

    [ObservableProperty]
    private bool _ehemaligeAnzeigen;

    [ObservableProperty]
    private string? _mehrbedarf;

    [ObservableProperty]
    private string? _naechsteBevorzugt;

    public ObservableCollection<SaldoZeileDto> Zeilen { get; } = [];

    partial void OnJahrChanged(int value) => _ = LadenAsync();
    partial void OnMonatChanged(int value) => _ = LadenAsync();
    partial void OnEhemaligeAnzeigenChanged(bool value) => _ = LadenAsync();

    protected override async Task LadenInternAsync()
    {
        var (jahr, monat) = (Jahr, Monat);
        var zeilen = await saldo.UebersichtAsync(jahr, monat, EhemaligeAnzeigen);
        if ((jahr, monat) != (Jahr, Monat))
            return;
        Sammlung.Fuelle(Zeilen, zeilen.OrderBy(z => z.RelativerSaldo));

        var aktive = Zeilen.Where(z => z.Aktiv && z.VerfuegbareTage > 0).ToList();
        var ueber = aktive.Count == 0 ? 0 : aktive[0].DiensteGesamt - aktive.Sum(z => z.Monatsmaximum);
        Mehrbedarf = ueber > 0
            ? $"Mehrbedarf: Im {Texte.Monat(monat)} gibt es {Texte.Anzahl(ueber, "Dienst", "Dienste")} mehr, als die Maxima aller Personen abdecken. Diese werden gleichmäßig und fair verteilt – deshalb kann der faire Anteil über dem Maximum liegen."
            : null;
        NaechsteBevorzugt = Zeilen.FirstOrDefault(z => z.Aktiv) is { } erste
            ? $"Als Nächstes bevorzugt: {erste.Kuerzel} ({erste.Bewertung})."
            : null;
        StatusMeldung = Zeilen.Count == 0 ? "Keine Daten für diesen Monat." : $"{Zeilen.Count} Personen";
    }

    [RelayCommand]
    private Task Aktualisieren() => LadenAsync();
}

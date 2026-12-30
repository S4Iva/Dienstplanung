using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public partial class DashboardViewModel(AuswertungService auswertung, Navigator navigator, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Dashboard";
    public override string Symbol => "\uE80F";

    [ObservableProperty]
    private DashboardDto? _daten;

    [ObservableProperty]
    private FairnessDto? _fairness;

    public ObservableCollection<TagesZeile> NaechsteTage { get; } = [];
    public ObservableCollection<DienstDto> OffeneDienste { get; } = [];
    public ObservableCollection<AbwesenheitDto> NaechsteAbwesenheiten { get; } = [];
    public ObservableCollection<WochenendVerteilungDto> Wochenendverteilung { get; } = [];
    public ObservableCollection<string> Warnungen { get; } = [];
    public ObservableCollection<ErsterSchrittDto> ErsteSchritte { get; } = [];

    [RelayCommand]
    private Task Aktualisieren() => LadenAsync();

    protected override async Task LadenInternAsync()
    {
        var d = await auswertung.DashboardAsync();
        Daten = d;
        Fairness = d.Fairness;
        Sammlung.Fuelle(NaechsteTage, d.NaechsteTage);
        Sammlung.Fuelle(OffeneDienste, d.OffeneDienste);
        Sammlung.Fuelle(NaechsteAbwesenheiten, d.NaechsteAbwesenheiten);
        Sammlung.Fuelle(Wochenendverteilung, d.Wochenendverteilung);
        Sammlung.Fuelle(Warnungen, d.Warnungen);
        Sammlung.Fuelle(ErsteSchritte, d.ErsteSchritte);
        StatusMeldung = $"Stand: {DateTime.Now:dd.MM.yyyy HH:mm}";
    }

    /// <summary>UI-002: Klick auf einen Schritt der Checkliste öffnet die passende Seite.</summary>
    [RelayCommand]
    private void SchrittOeffnen(ErsterSchrittDto? schritt)
    {
        if (schritt is null) return;
        if (schritt.Ziel == "Monatsplanung" && Daten is { } d)
            navigator.Zu<MonatsplanungViewModel>(m => m.SetzeMonat(d.Folgemonat.Jahr, d.Folgemonat.Monat));
        else
            navigator.Zu(schritt.Ziel switch
            {
                "Personenverwaltung" => typeof(PersonenViewModel),
                "Abwesenheiten" => typeof(AbwesenheitenViewModel),
                "Feiertage" => typeof(FeiertageViewModel),
                _ => typeof(MonatsplanungViewModel),
            });
    }

    [RelayCommand]
    private void FolgemonatOeffnen()
    {
        if (Daten is { } d)
            navigator.Zu<MonatsplanungViewModel>(m => m.SetzeMonat(d.Folgemonat.Jahr, d.Folgemonat.Monat));
    }

    [RelayCommand]
    private void DienstsaldoOeffnen() => navigator.Zu<DienstsaldoViewModel>();
}

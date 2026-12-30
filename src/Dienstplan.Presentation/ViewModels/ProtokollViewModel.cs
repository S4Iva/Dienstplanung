using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Enums;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public sealed record AktionAuswahl(AenderungsAktion? Aktion, string Name)
{
    public override string ToString() => Name;
}

public partial class ProtokollViewModel(AuswertungService auswertung, IDialogService dialog) : SeitenViewModel(dialog)
{
    private List<ChangeLogDto> _alle = [];

    public override string Titel => "Änderungsprotokoll";
    public override string Symbol => "\uE81C";

    public static IReadOnlyList<AktionAuswahl> Aktionen { get; } =
        [new(null, "alle Aktionen"), .. Enum.GetValues<AenderungsAktion>().Select(a => new AktionAuswahl(a, Texte.Aktion(a)))];

    public ObservableCollection<ChangeLogDto> Eintraege { get; } = [];
    public ObservableCollection<string> Monate { get; } = [];

    [ObservableProperty]
    private string? _filter;

    [ObservableProperty]
    private AenderungsAktion? _aktionFilter;

    [ObservableProperty]
    private string _monatFilter = AlleMonate;

    public const string AlleMonate = "alle Monate";

    [ObservableProperty]
    private ChangeLogDto? _ausgewaehlt;

    partial void OnFilterChanged(string? value) => Filtern();
    partial void OnAktionFilterChanged(AenderungsAktion? value) => Filtern();
    partial void OnMonatFilterChanged(string value) => Filtern();

    protected override async Task LadenInternAsync()
    {
        _alle = await auswertung.ProtokollAsync();
        var monat = MonatFilter;
        Sammlung.Fuelle(Monate, [AlleMonate, .. _alle.Select(e => e.MonatText).Where(m => m != "–").Distinct()
            .OrderByDescending(m => m[3..] + m[..2])]);
        MonatFilter = Monate.Contains(monat) ? monat : AlleMonate;
        Filtern();
    }

    /// <summary>UI-040: Suche über alle angezeigten Spalten, Filter nach Aktion und Monat.</summary>
    private void Filtern()
    {
        var f = Filter?.Trim();
        Sammlung.Fuelle(Eintraege, _alle.Where(e =>
            (string.IsNullOrEmpty(f) || e.Suchtext.Contains(f, StringComparison.CurrentCultureIgnoreCase))
            && (AktionFilter is null || e.Aktion == AktionFilter)
            && (MonatFilter == AlleMonate || e.MonatText == MonatFilter)));
        StatusMeldung = $"{Eintraege.Count} von {_alle.Count} Einträgen";
    }

    [RelayCommand]
    private Task Aktualisieren() => LadenAsync();
}

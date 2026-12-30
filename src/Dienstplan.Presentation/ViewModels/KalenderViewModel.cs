using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public sealed record AnsichtAuswahl(KalenderAnsicht Ansicht, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Kalender mit umschaltbarem Zeitraum (Monat, Quartal, Halbjahr, Jahr). Feiertage leicht gelb markiert.</summary>
public partial class KalenderViewModel(
    DienstplanService dienstplan, FeiertagsVerteilungService verteilung, Navigator navigator, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Kalender";
    public override string Symbol => "\uE8BF";

    public static IReadOnlyList<AnsichtAuswahl> Ansichten { get; } =
    [
        new(KalenderAnsicht.Monat, "Monat"),
        new(KalenderAnsicht.Quartal, "Quartal"),
        new(KalenderAnsicht.Halbjahr, "Halbjahr"),
        new(KalenderAnsicht.Jahr, "Jahr"),
    ];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Schrift), nameof(DetailsAnzeigen), nameof(NurStatus), nameof(ZeitraumText), nameof(MonatsSpalten), nameof(MonatsZeilen))]
    private KalenderAnsicht _ansicht = KalenderAnsicht.Quartal;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ZeitraumText))]
    private int _jahr = DateTime.Today.Year;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ZeitraumText))]
    private int _startMonat = (DateTime.Today.Month - 1) / 3 * 3 + 1;

    public ObservableCollection<KalenderMonatDto> Monate { get; } = [];

    private int Laenge => (int)Ansicht;

    /// <summary>UI-006: Monate nebeneinander statt untereinander – alle Monate ohne Scrollen sichtbar.</summary>
    public int MonatsSpalten => Ansicht switch { KalenderAnsicht.Monat => 1, KalenderAnsicht.Jahr => 4, _ => 3 };
    public int MonatsZeilen => Ansicht switch { KalenderAnsicht.Halbjahr => 2, KalenderAnsicht.Jahr => 3, _ => 1 };

    public double Schrift => Ansicht switch { KalenderAnsicht.Monat => 13, KalenderAnsicht.Quartal => 11.5, KalenderAnsicht.Halbjahr => 10.5, _ => 10 };

    /// <summary>Kürzel nur bis zur Halbjahresansicht; die Jahresansicht zeigt Status-Symbole (UI-020).</summary>
    public bool DetailsAnzeigen => Ansicht != KalenderAnsicht.Jahr;
    public bool NurStatus => Ansicht == KalenderAnsicht.Jahr;

    public string ZeitraumText => Ansicht switch
    {
        KalenderAnsicht.Monat => $"{Texte.Monat(StartMonat)} {Jahr}",
        KalenderAnsicht.Quartal => $"{(StartMonat - 1) / 3 + 1}. Quartal {Jahr}",
        KalenderAnsicht.Halbjahr => $"{(StartMonat - 1) / 6 + 1}. Halbjahr {Jahr}",
        _ => $"Jahr {Jahr}",
    };

    private bool _verschiebeGerade;

    partial void OnAnsichtChanged(KalenderAnsicht oldValue, KalenderAnsicht newValue)
    {
        if (_verschiebeGerade) return;
        // Liegt heute im bisher angezeigten Zeitraum, bleibt der heutige Monat sichtbar; sonst der bisherige Startmonat.
        var heute = DateTime.Today;
        var start = new DateTime(Jahr, StartMonat, 1);
        var bezug = heute >= start && heute < start.AddMonths((int)oldValue) ? heute.Month : StartMonat;
        StartMonat = (bezug - 1) / Laenge * Laenge + 1;
        _ = LadenAsync();
    }

    partial void OnJahrChanged(int value)
    {
        if (!_verschiebeGerade) _ = LadenAsync();
    }

    protected override async Task LadenInternAsync()
    {
        var (jahr, start, laenge) = (Jahr, StartMonat, Laenge);
        var monate = await dienstplan.KalenderAsync(jahr, start, laenge);
        if ((jahr, start, laenge) != (Jahr, StartMonat, Laenge))
            return;
        Sammlung.Fuelle(Monate, monate);
        StatusMeldung = $"{ZeitraumText}: {Monate.Sum(m => m.Zellen.Count(z => z?.IstFeiertag == true))} Feiertage, "
            + $"{Monate.Sum(m => m.TageMitOffenen)} Tage mit offenen Diensten.";
    }

    /// <summary>Klick auf einen Tag (UI-005): jeder Tag öffnet den Tagesdialog.</summary>
    [RelayCommand]
    private Task TagBearbeiten(KalenderTagDto? tag) => AusfuehrenAsync(async () =>
    {
        if (tag is null) return;
        var vm = new TagDialogViewModel(verteilung, dienstplan, Dialog, tag);
        if (!Dialog.ZeigeTagDialog(vm))
            return;
        if (vm.ZurMonatsplanung)
        {
            navigator.Zu<MonatsplanungViewModel>(m => m.SetzeMonat(tag.Datum.Year, tag.Datum.Month));
            return;
        }
        await LadenInternAsync();
        if (vm.Ergebnis is { } e) Melde(e);
    });

    /// <summary>Klick auf einen Monatstitel: Monatsansicht dieses Monats (UI-020).</summary>
    [RelayCommand]
    private Task MonatOeffnen(KalenderMonatDto? monat)
    {
        if (monat is null) return Task.CompletedTask;
        _verschiebeGerade = true;
        try
        {
            Ansicht = KalenderAnsicht.Monat;
            Jahr = monat.Jahr;
            StartMonat = monat.Monat;
        }
        finally
        {
            _verschiebeGerade = false;
        }
        return LadenAsync();
    }

    [RelayCommand]
    private Task Zurueck() => Verschieben(-Laenge);

    [RelayCommand]
    private Task Vor() => Verschieben(Laenge);

    [RelayCommand]
    private Task Heute()
    {
        var heute = DateTime.Today;
        return Setze(heute.Year, (heute.Month - 1) / Laenge * Laenge + 1);
    }

    private Task Verschieben(int monate)
    {
        var d = new DateTime(Jahr, StartMonat, 1).AddMonths(monate);
        return Setze(d.Year, d.Month);
    }

    private Task Setze(int jahr, int startMonat)
    {
        _verschiebeGerade = true;
        try
        {
            Jahr = jahr;
            StartMonat = startMonat;
        }
        finally
        {
            _verschiebeGerade = false;
        }
        return LadenAsync();
    }
}

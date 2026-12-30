using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

/// <summary>Feiertage: eine Tabelle mit Besetzung, Besetzen, Bearbeiten und Löschen (UI-019).</summary>
public partial class FeiertageViewModel(
    FeiertagService service, FeiertagsVerteilungService verteilung, DienstplanService dienstplan, IDialogService dialog)
    : SeitenViewModel(dialog)
{
    public override string Titel => "Feiertage";
    public override string Symbol => "\uE7C1";

    private List<FeiertagsUebersichtDto> _alleUebersicht = [];

    public ObservableCollection<FeiertagsUebersichtDto> Uebersicht { get; } = [];
    public ObservableCollection<Holiday> Feiertage { get; } = [];

    [ObservableProperty] private bool _nurOffene;
    [ObservableProperty] private string? _zusammenfassung;

    partial void OnNurOffeneChanged(bool value) => Filtern();

    private void Filtern()
    {
        Sammlung.Fuelle(Uebersicht, NurOffene ? _alleUebersicht.Where(u => u.Aktiv && u.Besetzt < 2) : _alleUebersicht);
        var aktive = _alleUebersicht.Where(u => u.Aktiv).ToList();
        var dienste = aktive.Count * 2;
        var besetzt = aktive.Sum(u => u.Besetzt);
        Zusammenfassung = aktive.Count == 0
            ? $"Für {VerteilungsJahr} sind keine aktiven Feiertage erfasst."
            : $"{aktive.Count} Feiertage {VerteilungsJahr}: {besetzt} von {dienste} Diensten zugeteilt oder geplant, {dienste - besetzt} noch ohne Person.";
    }

    private async Task UebersichtLadenAsync()
    {
        _alleUebersicht = await verteilung.UebersichtAsync(VerteilungsJahr);
        Filtern();
        Sammlung.Fuelle(Feiertage, (await service.AlleAsync()).Where(f => f.Datum.Year == VerteilungsJahr));
    }

    [RelayCommand]
    private Task BadenWuerttemberg() => AusfuehrenAsync(async () =>
    {
        var r = await service.BadenWuerttembergUebernehmenAsync(VerteilungsJahr);
        await LadenInternAsync();
        Melde(r.Text);
    });

    /// <summary>Öffnet den Tagesdialog (wie im Kalender) für einen Feiertag.</summary>
    [RelayCommand]
    private Task Besetzen(FeiertagsUebersichtDto? zeile) => AusfuehrenAsync(async () =>
    {
        if (zeile is null) return;
        if (!zeile.Aktiv)
        {
            Dialog.Info("Der Feiertag ist inaktiv und wird nicht geplant. Zum Besetzen bitte zuerst „Aktiv“ setzen und speichern.");
            return;
        }
        var vm = new TagDialogViewModel(verteilung, dienstplan, Dialog, await dienstplan.KalenderTagAsync(zeile.Datum));
        if (Dialog.ZeigeTagDialog(vm))
        {
            await UebersichtLadenAsync();
            if (vm.Ergebnis is { } e) Melde(e);
        }
    });

    /// <summary>Standard: Jahr des nächsten zu planenden Monats („Planungsjahr“).</summary>
    [ObservableProperty] private int _verteilungsJahr = DateTime.Today.AddMonths(1).Year;
    [ObservableProperty] private string? _verteilungsSeed;

    partial void OnVerteilungsJahrChanged(int value) => _ = LadenAsync();

    [ObservableProperty] private FeiertagsUebersichtDto? _ausgewaehlt;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(FormularTitel))] [NotifyCanExecuteChangedFor(nameof(LoeschenCommand))] private int _id;
    [ObservableProperty] private DateTime? _datum = DateTime.Today;
    [ObservableProperty] private string _bezeichnung = string.Empty;
    [ObservableProperty] private bool _aktiv = true;

    public string FormularTitel => Id == 0 ? "Feiertag hinzufügen" : "Feiertag bearbeiten";

    partial void OnAusgewaehltChanged(FeiertagsUebersichtDto? value)
    {
        if (value is null) return;
        Id = value.HolidayId;
        Datum = value.Datum.ToDateTime(TimeOnly.MinValue);
        Bezeichnung = value.Feiertag;
        Aktiv = value.Aktiv;
    }

    protected override Task LadenInternAsync() => UebersichtLadenAsync();

    [RelayCommand]
    private Task Verteilen() => AusfuehrenAsync(async () =>
    {
        int? seed = null;
        if (!string.IsNullOrWhiteSpace(VerteilungsSeed))
        {
            if (!int.TryParse(VerteilungsSeed, out var s)) { Dialog.Fehler("Der Seed muss eine ganze Zahl sein.", "Eingabe prüfen"); return; }
            seed = s;
        }
        if (_alleUebersicht.Any(z => !z.Geplant && z.Besetzt > 0) &&
            !Dialog.Bestaetigen($"Für {VerteilungsJahr} gibt es bereits Feiertagszuteilungen. Neu verteilen?\n\nBereits geplante Monate bleiben unverändert.", "Neu verteilen"))
            return;

        var r = await verteilung.VerteileAsync(VerteilungsJahr, seed);
        if (!r.Durchgefuehrt) { Melde(r.Meldung, MeldungsArt.Fehler); Dialog.Fehler(r.Meldung, "Feiertagsverteilung"); return; }
        await UebersichtLadenAsync();
        Melde(r.Meldung);
    }, "Feiertage werden verteilt …");

    [RelayCommand]
    private void Neu()
    {
        Ausgewaehlt = null;
        Id = 0;
        Datum = new DateTime(VerteilungsJahr, DateTime.Today.Month, Math.Min(DateTime.Today.Day, 28));
        Bezeichnung = string.Empty;
        Aktiv = true;
    }

    [RelayCommand]
    private Task Speichern() => AusfuehrenAsync(async () =>
    {
        if (Datum is null) { Dialog.Fehler("Bitte ein Datum wählen.", "Eingabe prüfen"); return; }
        var r = await service.SpeichernAsync(new Holiday { Id = Id, Datum = DateOnly.FromDateTime(Datum.Value), Bezeichnung = Bezeichnung, Aktiv = Aktiv });
        if (!r.Erfolg) { Melde(r.Text, MeldungsArt.Fehler); Dialog.Fehler(r.Text, "Eingabe prüfen"); return; }
        await LadenInternAsync();
        Neu();
        Melde(r.Text);
    });

    private bool KannLoeschen() => Id != 0;

    [RelayCommand(CanExecute = nameof(KannLoeschen))]
    private Task Loeschen() => AusfuehrenAsync(async () =>
    {
        if (!Dialog.Bestaetigen($"Feiertag „{Bezeichnung}“ löschen?", "Feiertag löschen")) return;
        var text = (await service.LoeschenAsync(Id)).Text;
        await LadenInternAsync();
        Neu();
        Melde(text);
    });
}

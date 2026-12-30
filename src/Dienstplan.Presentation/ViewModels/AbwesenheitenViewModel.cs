using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public sealed record AbwesenheitsTypAuswahl(AbwesenheitsTyp? Typ, string Name)
{
    public override string ToString() => Name;
}

public sealed record FilterAuswahl(int? Wert, string Name)
{
    public override string ToString() => Name;
}

public partial class AbwesenheitenViewModel(AbwesenheitService service, PersonService personen, DienstplanService dienstplan, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Abwesenheiten";
    public override string Symbol => "\uE163";

    public static IReadOnlyList<AbwesenheitsTypAuswahl> Typen { get; } =
        Enum.GetValues<AbwesenheitsTyp>().Select(t => new AbwesenheitsTypAuswahl(t, Texte.Abwesenheit(t))).ToList();

    public static IReadOnlyList<AbwesenheitsTypAuswahl> TypFilter { get; } =
        [new(null, "alle Arten"), .. Typen];

    public static IReadOnlyList<FilterAuswahl> JahrFilter { get; } =
        [new(null, "alle Jahre"), .. Jahre.Select(j => new FilterAuswahl(j, j.ToString(System.Globalization.CultureInfo.InvariantCulture)))];

    private List<AbwesenheitDto> _alle = [];

    public ObservableCollection<AbwesenheitDto> Abwesenheiten { get; } = [];
    public ObservableCollection<PersonAuswahl> Personen { get; } = [];
    public ObservableCollection<PersonAuswahl> PersonenFilter { get; } = [];

    [ObservableProperty] private bool _ehemaligeAnzeigen;
    [ObservableProperty] private int? _filterPerson;
    [ObservableProperty] private int? _filterJahr;
    [ObservableProperty] private AbwesenheitsTyp? _filterTyp;

    [ObservableProperty] private AbwesenheitDto? _ausgewaehlt;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(FormularTitel))] [NotifyCanExecuteChangedFor(nameof(LoeschenCommand))] private int _id;
    [ObservableProperty] private int? _personId;
    [ObservableProperty] private DateTime? _von = DateTime.Today;
    [ObservableProperty] private DateTime? _bis = DateTime.Today;
    [ObservableProperty] private AbwesenheitsTyp _typ = AbwesenheitsTyp.Urlaub;
    [ObservableProperty] private string? _bemerkung;
    [ObservableProperty] private string? _datumsFehler;

    public string FormularTitel => Id == 0 ? "Neue Abwesenheit" : "Abwesenheit bearbeiten";

    partial void OnAusgewaehltChanged(AbwesenheitDto? value)
    {
        if (value is null) return;
        Id = value.Id;
        PersonId = value.PersonId;
        Von = value.Von.ToDateTime(TimeOnly.MinValue);
        Bis = value.Bis.ToDateTime(TimeOnly.MinValue);
        Typ = value.Typ;
        Bemerkung = value.Bemerkung;
    }

    partial void OnVonChanged(DateTime? value)
    {
        DatumsFehler = null;
        if (value is { } v && (Bis is null || Bis < v)) Bis = v;
    }

    partial void OnBisChanged(DateTime? value) => DatumsFehler = null;
    partial void OnEhemaligeAnzeigenChanged(bool value) => _ = LadenAsync();
    partial void OnFilterPersonChanged(int? value) => Filtern();
    partial void OnFilterJahrChanged(int? value) => Filtern();
    partial void OnFilterTypChanged(AbwesenheitsTyp? value) => Filtern();

    protected override async Task LadenInternAsync()
    {
        var heute = personen.Heute;
        var auswahl = (await personen.AuswahlAsync(EhemaligeAnzeigen))
            .Select(p => new PersonAuswahl(p.Id, p.IstEhemalig(heute) ? $"{p.Kuerzel} (ehemalig)" : p.Kuerzel, Kuerzel: p.Kuerzel))
            .ToList();
        var person = PersonId;
        var filter = FilterPerson;
        Sammlung.Fuelle(Personen, auswahl);
        Sammlung.Fuelle(PersonenFilter, [new PersonAuswahl(null, "alle Personen"), .. auswahl]);
        PersonId = person;
        FilterPerson = auswahl.Any(p => p.Id == filter) ? filter : null;
        _alle = await service.AlleAsync(EhemaligeAnzeigen);
        Filtern();
    }

    private void Filtern() => Sammlung.Fuelle(Abwesenheiten, _alle.Where(a =>
        (FilterPerson is null || a.PersonId == FilterPerson)
        && (FilterJahr is not { } j || (a.Von.Year <= j && a.Bis.Year >= j))
        && (FilterTyp is null || a.Typ == FilterTyp)));

    [RelayCommand]
    private void Neu()
    {
        Ausgewaehlt = null;
        Id = 0;
        PersonId = FilterPerson;
        Von = Bis = DateTime.Today;
        Typ = AbwesenheitsTyp.Urlaub;
        Bemerkung = null;
        DatumsFehler = null;
    }

    [RelayCommand]
    private Task Speichern() => AusfuehrenAsync(async () =>
    {
        if (DatumsFehler is not null)
        {
            Dialog.Fehler(DatumsFehler, "Eingabe prüfen");
            return;
        }
        if (PersonId is null || Von is null || Bis is null)
        {
            Dialog.Fehler("Bitte Person, Von und Bis angeben.", "Eingabe prüfen");
            return;
        }
        var r = await service.SpeichernAsync(new Absence
        {
            Id = Id, PersonId = PersonId.Value, Von = DateOnly.FromDateTime(Von.Value), Bis = DateOnly.FromDateTime(Bis.Value), Typ = Typ, Bemerkung = Bemerkung,
        });
        if (!r.Erfolg)
        {
            Melde(r.Text, MeldungsArt.Fehler);
            Dialog.Fehler(r.Text, "Eingabe prüfen");
            return;
        }

        var text = r.Text;
        if (r.BetroffeneDienste.Count > 0)
            text = "Abwesenheit gespeichert. " + KonfliktAbarbeitung.Abarbeiten(dienstplan, Dialog, r.BetroffeneDienste,
                $"{Texte.Abwesenheit(Typ)} für {r.BetroffeneDienste[0].PersonKuerzel} wurde gespeichert.");

        // UI-010: Person und Art bleiben erhalten, der Zeitraum springt auf den Folgetag.
        var naechster = Bis.Value.AddDays(1);
        await LadenInternAsync();
        Ausgewaehlt = null;
        Id = 0;
        Von = Bis = naechster;
        Bemerkung = null;
        Melde(text, r.BetroffeneDienste.Count > 0 ? MeldungsArt.Warnung : MeldungsArt.Erfolg);
    });

    private bool KannLoeschen() => Id != 0;

    [RelayCommand(CanExecute = nameof(KannLoeschen))]
    private Task Loeschen() => AusfuehrenAsync(async () =>
    {
        if (!Dialog.Bestaetigen("Abwesenheit löschen?", "Abwesenheit löschen")) return;
        Melde((await service.LoeschenAsync(Id)).Text);
        await LadenInternAsync();
        Neu();
    });

    [RelayCommand]
    private void DatumUngueltig(string? eingabe) =>
        DatumsFehler = $"„{eingabe}“ ist kein gültiges Datum – bitte im Format TT.MM.JJJJ eingeben.";
}

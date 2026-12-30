using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

/// <summary>Zeile der Personentabelle mit Kennzeichnung ehemaliger Personen (§31.3, UI-033).</summary>
public sealed record PersonZeile(Person Person, bool Ehemalig)
{
    public int Id => Person.Id;
    public string KuerzelText => Ehemalig ? $"{Person.Kuerzel} (ehemalig)" : Person.Kuerzel;
    public override string ToString() => KuerzelText;
}

public partial class PersonenViewModel(PersonService service, DienstplanService dienstplan, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Personenverwaltung";
    public override string Symbol => "\uE716";

    public const string Datenschutzhinweis = "Nur für die Dienstplanung. Bitte keine Gesundheits-, Krankheits- oder privaten Angaben eintragen.";

    private List<PersonZeile> _alle = [];

    public ObservableCollection<PersonZeile> Personen { get; } = [];

    [ObservableProperty] private bool _ehemaligeAnzeigen;
    [ObservableProperty] private string? _suche;
    [ObservableProperty] private PersonZeile? _ausgewaehltePerson;

    // Bearbeitungsfelder
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(LoeschenCommand))] private int _id;
    [ObservableProperty] private string _kuerzel = string.Empty;
    [ObservableProperty] private string? _name;
    [ObservableProperty] private string? _bemerkung;
    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))] private string _pensumText = "100";
    [ObservableProperty] private string? _pensumFehler;
    [ObservableProperty] private bool _kannGyn = true;
    [ObservableProperty] private bool _kannGeburtshilfe = true;
    [ObservableProperty] private bool _erfahrenGyn;
    [ObservableProperty] private bool _erfahrenGeburtshilfe;
    [ObservableProperty] private bool _aktiv = true;
    [ObservableProperty] private bool _kannMontags = true;
    [ObservableProperty] private bool _kannDienstags = true;
    [ObservableProperty] private bool _kannMittwochs = true;
    [ObservableProperty] private bool _kannDonnerstags = true;
    [ObservableProperty] private bool _kannFreitags = true;
    [ObservableProperty] private bool _kannSamstags = true;
    [ObservableProperty] private bool _kannSonntags = true;
    [ObservableProperty] private DateTime? _eintrittsdatum;
    [ObservableProperty] private DateTime? _austrittsdatum;
    [ObservableProperty] private string? _datumsFehler;

    public string FormularTitel => Id == 0 ? "Neue Person" : $"Person bearbeiten: {Kuerzel}";

    public string MonatsmaximumText => Eingaben.PruefePensum(PensumText, out var p) is null
        ? $"Max. Dienste/Monat bei voller Verfügbarkeit: {Domain.Rules.MonatsmaximumRegel.Berechne(p)}"
        : string.Empty;

    private PersonFormular? _geladen;
    private bool _wechsleGerade;

    private sealed record PersonFormular(
        int Id, string Kuerzel, string? Name, string? Bemerkung, string Pensum, bool Gyn, bool Gh, bool ErfGyn, bool ErfGh, bool Aktiv,
        bool Mo, bool Di, bool Mi, bool Do, bool Fr, bool Sa, bool So, DateTime? Ein, DateTime? Aus);

    private PersonFormular Formular() => new(Id, Kuerzel.Trim(), Leer(Name), Leer(Bemerkung), PensumText.Trim(), KannGyn, KannGeburtshilfe,
        ErfahrenGyn, ErfahrenGeburtshilfe, Aktiv, KannMontags, KannDienstags, KannMittwochs, KannDonnerstags, KannFreitags, KannSamstags, KannSonntags,
        Eintrittsdatum, Austrittsdatum);

    private static string? Leer(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    /// <summary>UI-028: ungespeicherte Änderungen im Formular.</summary>
    public bool HatAenderungen => _geladen is not null && Formular() != _geladen;

    partial void OnIdChanged(int value) => OnPropertyChanged(nameof(FormularTitel));
    partial void OnKuerzelChanged(string value) => OnPropertyChanged(nameof(FormularTitel));
    partial void OnEhemaligeAnzeigenChanged(bool value) => Filtern();
    partial void OnSucheChanged(string? value) => Filtern();
    partial void OnEintrittsdatumChanged(DateTime? value) => DatumsFehler = null;
    partial void OnAustrittsdatumChanged(DateTime? value) => DatumsFehler = null;

    partial void OnPensumTextChanged(string value)
    {
        PensumFehler = Eingaben.PruefePensum(value, out _);
        OnPropertyChanged(nameof(MonatsmaximumText));
    }

    partial void OnAusgewaehltePersonChanged(PersonZeile? oldValue, PersonZeile? newValue)
    {
        if (_wechsleGerade || newValue is null || newValue.Id == Id) return;
        if (HatAenderungen)
        {
            var antwort = Dialog.JaNeinAbbrechen($"Die Änderungen an {(Id == 0 ? "der neuen Person" : Kuerzel)} sind noch nicht gespeichert.\n\nJetzt speichern?\n\nJa = speichern · Nein = verwerfen · Abbrechen = weiter bearbeiten",
                "Ungespeicherte Änderungen");
            if (antwort is null)
            {
                _ = AuswahlZuruecksetzenAsync(oldValue);
                return;
            }
            if (antwort == true)
            {
                _ = SpeichernUndWechselnAsync(newValue);
                return;
            }
        }
        Lade(newValue.Person);
    }

    private async Task AuswahlZuruecksetzenAsync(PersonZeile? vorher)
    {
        await Task.Yield();
        _wechsleGerade = true;
        AusgewaehltePerson = vorher;
        _wechsleGerade = false;
    }

    private async Task SpeichernUndWechselnAsync(PersonZeile ziel)
    {
        if (await SpeichernInternAsync(neuLaden: false))
        {
            await LadenInternAsync();
            var neu = Personen.FirstOrDefault(p => p.Id == ziel.Id);
            if (neu is not null) Lade(neu.Person);
            _wechsleGerade = true;
            AusgewaehltePerson = neu;
            _wechsleGerade = false;
        }
    }

    private void Lade(Person value)
    {
        Id = value.Id;
        Kuerzel = value.Kuerzel;
        Name = value.Name;
        Bemerkung = value.Bemerkung;
        PensumText = value.PensumProzent.ToString(System.Globalization.CultureInfo.InvariantCulture);
        KannGyn = value.KannGyn;
        KannGeburtshilfe = value.KannGeburtshilfe;
        ErfahrenGyn = value.ErfahrenGyn;
        ErfahrenGeburtshilfe = value.ErfahrenGeburtshilfe;
        Aktiv = value.Aktiv;
        KannMontags = value.KannMontags;
        KannDienstags = value.KannDienstags;
        KannMittwochs = value.KannMittwochs;
        KannDonnerstags = value.KannDonnerstags;
        KannFreitags = value.KannFreitags;
        KannSamstags = value.KannSamstags;
        KannSonntags = value.KannSonntags;
        Eintrittsdatum = value.Eintrittsdatum?.ToDateTime(TimeOnly.MinValue);
        Austrittsdatum = value.Austrittsdatum?.ToDateTime(TimeOnly.MinValue);
        _geladen = Formular();
        OnPropertyChanged(nameof(FormularTitel));
    }

    protected override async Task LadenInternAsync()
    {
        var heute = service.Heute;
        _alle = (await service.AlleAsync()).Select(p => new PersonZeile(p, p.IstEhemalig(heute))).ToList();
        Filtern();
        if (_geladen is null) Neu();
    }

    private void Filtern()
    {
        var s = Suche?.Trim();
        _wechsleGerade = true;
        try
        {
            Sammlung.Fuelle(Personen, _alle.Where(p => (EhemaligeAnzeigen || !p.Ehemalig) && (string.IsNullOrEmpty(s)
                || $"{p.Person.Kuerzel} {p.Person.Name} {p.Person.Bemerkung}".Contains(s, StringComparison.CurrentCultureIgnoreCase))));
            AusgewaehltePerson = Personen.FirstOrDefault(p => p.Id == Id && Id != 0);
        }
        finally
        {
            _wechsleGerade = false;
        }
    }

    [RelayCommand]
    private void Neu()
    {
        if (HatAenderungen && !Dialog.Bestaetigen("Die Änderungen im Formular sind noch nicht gespeichert. Verwerfen?", "Ungespeicherte Änderungen"))
            return;
        _wechsleGerade = true;
        AusgewaehltePerson = null;
        _wechsleGerade = false;
        Id = 0;
        Kuerzel = string.Empty;
        Name = Bemerkung = null;
        PensumText = "100";
        KannGyn = KannGeburtshilfe = true;
        ErfahrenGyn = ErfahrenGeburtshilfe = false;
        Aktiv = true;
        KannMontags = KannDienstags = KannMittwochs = KannDonnerstags = KannFreitags = KannSamstags = KannSonntags = true;
        Eintrittsdatum = Austrittsdatum = null;
        _geladen = Formular();
        OnPropertyChanged(nameof(FormularTitel));
    }

    private bool KannSpeichern() => Eingaben.PruefePensum(PensumText, out _) is null;

    [RelayCommand(CanExecute = nameof(KannSpeichern))]
    private Task Speichern() => AusfuehrenAsync(async () => await SpeichernInternAsync(neuLaden: true));

    private async Task<bool> SpeichernInternAsync(bool neuLaden)
    {
        if (Eingaben.PruefePensum(PensumText, out var pensum) is { } fehler)
        {
            PensumFehler = fehler;
            Dialog.Fehler(fehler, "Eingabe prüfen");
            return false;
        }

        var wirdDeaktiviert = !Aktiv && Id != 0 && _alle.FirstOrDefault(p => p.Id == Id)?.Person.Aktiv == true;
        if (wirdDeaktiviert)
        {
            var anzahl = await service.KuenftigeDiensteAsync(Id);
            if (!Dialog.Bestaetigen($"{Kuerzel} deaktivieren?\n\nDie Person wird nicht mehr eingeplant und in Listen ausgeblendet (Schalter „Ehemalige anzeigen“). "
                    + (anzahl > 0 ? $"Sie ist noch für {Application.DTOs.Texte.Anzahl(anzahl, "künftigen Dienst", "künftige Dienste")} eingeteilt – dafür öffnet sich anschließend der Ausfall-Dialog. " : string.Empty)
                    + "Ein Jahr nach der Deaktivierung wird sie automatisch gelöscht bzw. anonymisiert.", "Person deaktivieren"))
                return false;
        }

        var person = new Person
        {
            Id = Id, Kuerzel = Kuerzel, Name = Name, Bemerkung = Bemerkung, PensumProzent = pensum,
            KannGyn = KannGyn, KannGeburtshilfe = KannGeburtshilfe, ErfahrenGyn = ErfahrenGyn, ErfahrenGeburtshilfe = ErfahrenGeburtshilfe, Aktiv = Aktiv,
            KannMontags = KannMontags, KannDienstags = KannDienstags, KannMittwochs = KannMittwochs, KannDonnerstags = KannDonnerstags,
            KannFreitags = KannFreitags, KannSamstags = KannSamstags, KannSonntags = KannSonntags,
            Eintrittsdatum = Eintrittsdatum is { } ein ? DateOnly.FromDateTime(ein) : null,
            Austrittsdatum = Austrittsdatum is { } aus ? DateOnly.FromDateTime(aus) : null,
        };
        var r = await service.SpeichernAsync(person);
        if (!r.Erfolg)
        {
            Melde(r.Text, MeldungsArt.Fehler);
            Dialog.Fehler(r.Text, "Eingabe prüfen");
            return false;
        }

        var text = r.Text;
        if (r.BetroffeneDienste.Count > 0)
            text += " " + KonfliktAbarbeitung.Abarbeiten(dienstplan, Dialog, r.BetroffeneDienste, $"{person.Kuerzel} wurde gespeichert, ist aber nicht mehr für alle geplanten Dienste einsetzbar.");

        if (neuLaden)
        {
            // UI-028: gespeicherte Person bleibt ausgewählt.
            await LadenInternAsync();
            var gespeichert = _alle.FirstOrDefault(p => p.Id == r.Id);
            if (gespeichert is not null)
            {
                if (gespeichert.Ehemalig && !EhemaligeAnzeigen) EhemaligeAnzeigen = true;
                Lade(gespeichert.Person);
                Filtern();
            }
        }
        else
        {
            _geladen = Formular();
        }
        Melde(text, r.BetroffeneDienste.Count > 0 ? MeldungsArt.Warnung : MeldungsArt.Erfolg);
        return true;
    }

    private bool KannLoeschen() => Id != 0;

    [RelayCommand(CanExecute = nameof(KannLoeschen))]
    private Task Loeschen() => AusfuehrenAsync(async () =>
    {
        if (!Dialog.Bestaetigen($"Person {Kuerzel} löschen?\n\nPersonen mit Diensten werden stattdessen deaktiviert.", "Person löschen")) return;
        var r = await service.LoeschenAsync(Id);
        var text = r.Text;
        if (r.BetroffeneDienste.Count > 0)
            text += " " + KonfliktAbarbeitung.Abarbeiten(dienstplan, Dialog, r.BetroffeneDienste, text);
        _geladen = null;
        await LadenInternAsync();
        Melde(text, r.Erfolg ? MeldungsArt.Erfolg : MeldungsArt.Fehler);
    });

    [RelayCommand]
    private void DatumUngueltig(string? eingabe) =>
        DatumsFehler = $"„{eingabe}“ ist kein gültiges Datum – bitte im Format TT.MM.JJJJ eingeben.";
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

/// <summary>Eintrag der Personenauswahl. Gesperrte Personen sind sichtbar, aber nicht wählbar (UI-003).</summary>
public sealed record PersonAuswahl(int? Id, string Text, bool Zulaessig = true, string? Grund = null, string? Kuerzel = null)
{
    public override string ToString() => Text;
}

/// <summary>Dialog für manuelle Änderung (§15) bzw. Ausfall mit Ersatz-/Tauschvorschlägen (§16).</summary>
public partial class DienstDialogViewModel(DienstplanService dienstplan, IDialogService dialog, DienstDto dienst, bool istAusfall) : ObservableObject
{
    public event EventHandler<bool>? SchliessenAngefordert;

    public DienstDto Dienst { get; } = dienst;
    public bool IstAusfall { get; } = istAusfall;
    public bool IstAenderung => !IstAusfall;

    /// <summary>false, wenn die sperrende Abwesenheit bereits erfasst ist (§31.1 Nr. 2) – dann kein zusätzlicher Ausfall-Eintrag.</summary>
    public bool AusfallEintragAnlegen { get; init; } = true;

    /// <summary>Zusatzinformation, z. B. „Dienst 1 von 3: … hat Urlaub“.</summary>
    public string? Kontext { get; init; }

    public string Titel => IstAusfall
        ? $"Ausfall: {Dienst.Datum:dddd, dd.MM.yyyy} – {Dienst.TypText} ({Dienst.Kurz})"
        : $"Dienst ändern: {Dienst.Datum:dddd, dd.MM.yyyy} – {Dienst.TypText}";

    public string? Ergebnis { get; private set; }

    public ObservableCollection<PersonAuswahl> Personen { get; } = [];
    public ObservableCollection<ErsatzVorschlagDto> Ersatzvorschlaege { get; } = [];
    public ObservableCollection<TauschVorschlagDto> Tauschvorschlaege { get; } = [];
    public ObservableCollection<string> Harte { get; } = [];
    public ObservableCollection<string> Folgewochenende { get; } = [];
    public ObservableCollection<string> Warnungen { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SpeichernText))]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private PersonAuswahl? _ausgewaehltePerson;

    [ObservableProperty]
    private ErsatzVorschlagDto? _ausgewaehlterErsatz;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(TauschenCommand))]
    private TauschVorschlagDto? _ausgewaehlterTausch;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private bool _warnungenBestaetigt;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private bool _wochenendAusnahmeBestaetigt;

    [ObservableProperty]
    private string? _begruendung;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private bool _istBlockiert;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private bool _benoetigtBestaetigung;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private bool _benoetigtWochenendAusnahme;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeichernCommand))]
    private bool _pruefungLaeuft;

    [ObservableProperty]
    private string? _meldung;

    /// <summary>Beschriftung der Primärschaltfläche (UI-016).</summary>
    public string SpeichernText => IstAusfall
        ? AusgewaehltePerson?.Kuerzel is { } k ? $"Ersatz {k} eintragen" : "Ersatz eintragen"
        : "Speichern";

    private int _pruefNummer;

    public async Task LadenAsync()
    {
        try
        {
            var liste = new List<PersonAuswahl>();
            if (!IstAusfall)
            {
                liste.Add(new PersonAuswahl(null, "– OFFEN (keine Person) –"));
                if (Dienst.PersonId is { } aktuell)
                    liste.Add(new PersonAuswahl(aktuell, $"{Dienst.PersonKuerzel}  ·  aktuell eingeteilt", Kuerzel: Dienst.PersonKuerzel));
            }
            liste.AddRange((await KandidatenAsync()).Select(k => new PersonAuswahl(k.PersonId, k.Text, k.Zulaessig, k.SperrDetail, k.Kuerzel)));
            Sammlung.Fuelle(Personen, liste);

            if (IstAusfall)
            {
                Sammlung.Fuelle(Ersatzvorschlaege, await dienstplan.ErsatzVorschlaegeAsync(Dienst.Id));
                Sammlung.Fuelle(Tauschvorschlaege, await dienstplan.TauschVorschlaegeAsync(Dienst.Id));
                // UI-016: bester Vorschlag vorausgewählt; OFFEN nur über eigene Schaltfläche.
                AusgewaehlterErsatz = Ersatzvorschlaege.FirstOrDefault();
                AusgewaehltePerson = AusgewaehlterErsatz is { } e ? Personen.FirstOrDefault(p => p.Id == e.PersonId) : null;
                Meldung = Ersatzvorschlaege.Count == 0 && Tauschvorschlaege.Count == 0
                    ? "Keine regelkonformen Ersatz- oder Tauschvorschläge gefunden. Der Dienst kann über „Ohne Ersatz (OFFEN) speichern“ offen gelassen werden."
                    : null;
            }
            else
            {
                AusgewaehltePerson = Personen.FirstOrDefault(p => p.Id == Dienst.PersonId) ?? Personen[0];
            }
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }

    protected virtual async Task<IReadOnlyList<PersonPruefungDto>> KandidatenAsync() =>
        await dienstplan.KandidatenPruefungAsync(Dienst.Id, IstAusfall);

    protected virtual Task<PruefungsDto> PruefeAsync(int? personId) => dienstplan.PruefeAenderungAsync(Dienst.Id, personId, IstAusfall);

    partial void OnAusgewaehlterErsatzChanged(ErsatzVorschlagDto? value)
    {
        if (value is not null)
            AusgewaehltePerson = Personen.FirstOrDefault(p => p.Id == value.PersonId);
    }

    partial void OnAusgewaehltePersonChanged(PersonAuswahl? value) => _ = PruefenAsync();

    /// <summary>Prüft die gewählte Person. Ergebnisse früherer Auswahlen werden verworfen (UI-034).</summary>
    public async Task PruefenAsync()
    {
        var nummer = ++_pruefNummer;
        var person = AusgewaehltePerson;
        WarnungenBestaetigt = false;
        WochenendAusnahmeBestaetigt = false;
        Leeren();
        if (person is null || (!IstAusfall && person.Id == Dienst.PersonId))
            return;

        PruefungLaeuft = true;
        try
        {
            var p = await PruefeAsync(person.Id);
            if (nummer != _pruefNummer)
                return;
            Sammlung.Fuelle(Harte, p.Harte);
            Sammlung.Fuelle(Folgewochenende, p.Folgewochenende);
            Sammlung.Fuelle(Warnungen, p.Warnungen);
            IstBlockiert = p.IstBlockiert;
            BenoetigtBestaetigung = p.BenoetigtBestaetigung;
            BenoetigtWochenendAusnahme = p.BenoetigtWochenendAusnahme;
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            if (nummer == _pruefNummer)
                Meldung = ex.Message;
        }
        finally
        {
            if (nummer == _pruefNummer)
                PruefungLaeuft = false;
        }
    }

    private void Leeren()
    {
        Harte.Clear();
        Folgewochenende.Clear();
        Warnungen.Clear();
        IstBlockiert = BenoetigtBestaetigung = BenoetigtWochenendAusnahme = false;
    }

    private bool KannSpeichern() => !PruefungLaeuft && !IstBlockiert
        && AusgewaehltePerson is not null
        && (!IstAusfall || AusgewaehltePerson.Id is not null)
        && (!BenoetigtBestaetigung || WarnungenBestaetigt)
        && (!BenoetigtWochenendAusnahme || WochenendAusnahmeBestaetigt);

    [RelayCommand(CanExecute = nameof(KannSpeichern))]
    private async Task Speichern()
    {
        try
        {
            var r = IstAusfall
                ? await dienstplan.AusfallErsetzenAsync(Dienst.Id, AusgewaehltePerson?.Id, Begruendung, WarnungenBestaetigt, WochenendAusnahmeBestaetigt, AusfallEintragAnlegen)
                : await dienstplan.AendereDienstAsync(Dienst.Id, AusgewaehltePerson?.Id, Begruendung, WarnungenBestaetigt, WochenendAusnahmeBestaetigt);
            Uebernehme(r);
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }

    /// <summary>UI-016: OFFEN lassen ist eine bewusste, getrennte Aktion.</summary>
    [RelayCommand]
    private async Task OhneErsatzSpeichern()
    {
        try
        {
            var r = await dienstplan.AusfallErsetzenAsync(Dienst.Id, null, Begruendung, false, false, AusfallEintragAnlegen);
            if (!r.Durchgefuehrt && r.Harte.Count == 0 && r.Warnungen.Count > 0
                && dialog.Bestaetigen("Den Dienst ohne Ersatz OFFEN lassen?\n\n• " + string.Join("\n• ", r.Warnungen), "Ohne Ersatz speichern"))
                r = await dienstplan.AusfallErsetzenAsync(Dienst.Id, null, Begruendung, true, false, AusfallEintragAnlegen);
            Uebernehme(r);
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }

    private void Uebernehme(AenderungsErgebnis r)
    {
        if (r.Durchgefuehrt)
        {
            Ergebnis = r.Meldung;
            SchliessenAngefordert?.Invoke(this, true);
            return;
        }

        Sammlung.Fuelle(Harte, r.Harte);
        Sammlung.Fuelle(Folgewochenende, r.Folgewochenende);
        Sammlung.Fuelle(Warnungen, r.Warnungen);
        IstBlockiert = r.Harte.Count > 0;
        BenoetigtBestaetigung = r.Warnungen.Count > 0;
        BenoetigtWochenendAusnahme = r.Folgewochenende.Count > 0;
        Meldung = r.Meldung;
    }

    private bool KannTauschen() => AusgewaehlterTausch is not null;

    [RelayCommand(CanExecute = nameof(KannTauschen))]
    private async Task Tauschen()
    {
        if (AusgewaehlterTausch is not { } t)
            return;

        var text = $"Tausch ausführen?\n\n{t.Beschreibung}.";
        if (t.Warnungen.Count > 0)
            text += "\n\nRegelwarnungen:\n• " + string.Join("\n• ", t.Warnungen);
        if (!dialog.Bestaetigen(text, "Tausch bestätigen"))
            return;

        try
        {
            var r = await dienstplan.TauscheAsync(Dienst.Id, t.GegenDutyId, Begruendung, tauschBestaetigt: true, warnungenBestaetigt: true,
                alsAusfall: IstAusfall && AusfallEintragAnlegen);
            if (r.Durchgefuehrt)
            {
                Ergebnis = r.Meldung;
                SchliessenAngefordert?.Invoke(this, true);
            }
            else
            {
                Meldung = r.Meldung + (r.Harte.Count > 0 ? "\n" + string.Join("\n", r.Harte) : string.Empty);
            }
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }
}

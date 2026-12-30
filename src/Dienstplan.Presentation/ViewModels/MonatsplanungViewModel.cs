using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Enums;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public sealed record MonatsAuswahl(int Nummer, string Name)
{
    public override string ToString() => Name;
}

public partial class MonatsplanungViewModel(
    DienstplanService dienstplan, AuswertungService auswertung, Navigator navigator, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Monatsplanung";
    public override string Symbol => "\uE787";

    public static IReadOnlyList<MonatsAuswahl> Monate { get; } =
        Enumerable.Range(1, 12).Select(m => new MonatsAuswahl(m, Texte.Monat(m))).ToList();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MonatsTitel))]
    private int _jahr = DateTime.Today.AddMonths(1).Year;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MonatsTitel))]
    private int _monat = DateTime.Today.AddMonths(1).Month;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlanInfo), nameof(PlanInfoTooltip), nameof(StatusText), nameof(IstFreigegeben), nameof(IstEntwurf), nameof(HatPlan), nameof(GenerierenText))]
    [NotifyCanExecuteChangedFor(nameof(FreigebenCommand), nameof(ExportierenCommand))]
    private MonatsplanDto? _plan;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GynAendernCommand), nameof(GeburtshilfeAendernCommand), nameof(GynAusfallCommand), nameof(GeburtshilfeAusfallCommand))]
    private TagesZeile? _ausgewaehlterTag;

    [ObservableProperty]
    private string? _seedEingabe;

    [ObservableProperty]
    private bool _manuelleAenderungenBeibehalten = true;

    /// <summary>§31.1 Nr. 1: Grund, warum nicht (mehr) generiert werden darf; null = erlaubt.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerierenCommand))]
    [NotifyPropertyChangedFor(nameof(GenerierenTooltip))]
    private string? _generierenGesperrt;

    [ObservableProperty]
    private PlanungsHinweisGruppe? _ausgewaehlterHinweis;

    public ObservableCollection<TagesZeile> Tage { get; } = [];
    public ObservableCollection<PlanungsHinweisGruppe> Hinweise { get; } = [];

    public string MonatsTitel => $"{Texte.Monat(Monat)} {Jahr}";
    public bool HatPlan => Plan?.Vorhanden == true;
    public bool IstFreigegeben => Plan?.Status == PlanStatus.Freigegeben;
    public bool IstEntwurf => Plan?.Status == PlanStatus.Entwurf;
    public string StatusText => Texte.PlanStatus(Plan?.Status);
    public string GenerierenText => IstFreigegeben ? "Neu planen …" : HatPlan ? "Neu generieren …" : "Plan generieren";
    public string GenerierenTooltip => GenerierenGesperrt ?? "Verteilt alle Dienste des Monats automatisch nach den Planungsregeln.";

    public string PlanInfo => Plan is null || !Plan.Vorhanden
        ? $"Für {MonatsTitel} gibt es noch keinen Plan."
        : $"Version vom {Plan.ErstelltAm:dd.MM.yyyy HH:mm} · {Plan.AnzahlDienste} Dienste · offene Dienste: {Plan.OffeneDienste}"
          + (Plan.Konflikte > 0 ? $" · Konflikte: {Plan.Konflikte}" : string.Empty);

    /// <summary>Technische Angabe nur im Tooltip (UI-026).</summary>
    public string? PlanInfoTooltip => HatPlan ? $"Seed {Plan!.Seed} – mit demselben Seed und denselben Daten entsteht derselbe Plan (siehe „Erweiterte Optionen“)." : null;

    public string HinweiseTitel => $"Hinweise zu {MonatsTitel} ({Hinweise.Count})";

    private bool _monatWirdGesetzt;

    partial void OnJahrChanged(int value)
    {
        if (!_monatWirdGesetzt) _ = LadenAsync();
    }

    partial void OnMonatChanged(int value)
    {
        if (!_monatWirdGesetzt) _ = LadenAsync();
    }

    partial void OnAusgewaehlterHinweisChanged(PlanungsHinweisGruppe? value)
    {
        if (value is not null)
            AusgewaehlterTag = Tage.FirstOrDefault(t => t.Datum == value.ErsterTag) ?? AusgewaehlterTag;
    }

    /// <summary>Setzt Jahr und Monat gemeinsam, ohne zwischendurch zu laden (UI-023).</summary>
    public void SetzeMonat(int jahr, int monat)
    {
        _monatWirdGesetzt = true;
        try
        {
            Jahr = jahr;
            Monat = monat;
        }
        finally
        {
            _monatWirdGesetzt = false;
        }
    }

    public override void Zuruecksetzen()
    {
        base.Zuruecksetzen();
        Plan = null;
        Tage.Clear();
        Hinweise.Clear();
        OnPropertyChanged(nameof(HinweiseTitel));
    }

    protected override async Task LadenInternAsync()
    {
        var (jahr, monat) = (Jahr, Monat);
        var (plan, hinweise) = await LadeDatenAsync(jahr, monat);
        if ((jahr, monat) != (Jahr, Monat))
            return; // UI-023: veraltete Antwort einer früheren Auswahl verwerfen.

        var auswahl = AusgewaehlterTag?.Datum;
        Plan = plan;
        Sammlung.Fuelle(Tage, plan.Tage);
        Sammlung.Fuelle(Hinweise, PlanungsHinweisGruppe.Gruppiere(hinweise));
        OnPropertyChanged(nameof(HinweiseTitel));
        GenerierenGesperrt = GesperrtGrund(jahr, monat);
        AusgewaehlterTag = Tage.FirstOrDefault(t => t.Datum == auswahl);
    }

    protected virtual async Task<(MonatsplanDto Plan, IReadOnlyList<PlanungsHinweisDto> Hinweise)> LadeDatenAsync(int jahr, int monat) =>
        await dienstplan.LadeMonatMitHinweisenAsync(jahr, monat);

    protected virtual string? GesperrtGrund(int jahr, int monat) => dienstplan.GenerierenGesperrtGrund(jahr, monat);

    [RelayCommand]
    private Task VorherigerMonat() => Wechsle(-1);

    [RelayCommand]
    private Task NaechsterMonat() => Wechsle(1);

    private Task Wechsle(int delta)
    {
        var d = new DateTime(Jahr, Monat, 1).AddMonths(delta);
        SetzeMonat(d.Year, d.Month);
        return LadenAsync();
    }

    private bool KannGenerieren() => GenerierenGesperrt is null;

    [RelayCommand(CanExecute = nameof(KannGenerieren))]
    private Task Generieren() => AusfuehrenAsync(async () =>
    {
        int? seed = null;
        if (!string.IsNullOrWhiteSpace(SeedEingabe))
        {
            if (!int.TryParse(SeedEingabe, out var s))
            {
                Dialog.Fehler("Der Seed muss eine ganze Zahl sein.", "Eingabe prüfen");
                return;
            }
            seed = s;
        }

        if (Plan is { Vorhanden: true } alt && alt.Status != PlanStatus.Freigegeben &&
            !Dialog.Bestaetigen($"Für {alt.Titel} existiert bereits ein Plan. Soll er neu generiert werden?\n\n"
                + $"Alle {alt.AnzahlDienste} Dienste vom {Zeitraum()} werden neu verteilt; die bisherige Version wird archiviert."
                + (ManuelleAenderungenBeibehalten ? "\nManuell geänderte Dienste (✎) werden beibehalten." : "\nManuelle Änderungen werden NICHT übernommen."),
                "Plan neu generieren"))
            return;

        var r = await dienstplan.GeneriereAsync(Jahr, Monat, seed, false, ManuelleAenderungenBeibehalten);
        if (r.BestaetigungErforderlich)
        {
            if (!Dialog.Bestaetigen($"{r.Meldung}\n\nAlle {Plan?.AnzahlDienste} Dienste vom {Zeitraum()} werden neu verteilt, der festgeschriebene Dienstsaldo wird aufgehoben "
                    + "und der Plan ist danach wieder ein Entwurf.\n\nMöchten Sie den freigegebenen Plan wirklich überschreiben? Die Aktion wird protokolliert.", "Freigegebener Plan"))
                return;
            r = await dienstplan.GeneriereAsync(Jahr, Monat, seed, true, ManuelleAenderungenBeibehalten);
        }

        if (!r.Durchgefuehrt)
        {
            Melde(r.Meldung, MeldungsArt.Warnung);
            if (r.PersonenFehlen)
            {
                if (Dialog.Bestaetigen(r.Meldung + "\n\nJetzt zur Personenverwaltung wechseln?", "Keine Personen"))
                    navigator.Zu<PersonenViewModel>();
            }
            else
            {
                Dialog.Fehler(r.Meldung, "Plan nicht erstellt");
            }
            return;
        }

        await LadenInternAsync();
        var offen = Plan?.OffeneDienste ?? 0;
        Melde(r.Meldung + (offen > 0 ? " OFFENE Dienste sind rot markiert und rechts unter „Hinweise“ aufgeführt." : string.Empty),
            offen > 0 ? MeldungsArt.Warnung : MeldungsArt.Erfolg);
    }, "Plan wird erstellt …");

    private string Zeitraum()
    {
        var start = new DateOnly(Jahr, Monat, 1);
        return Texte.Zeitraum(start, start.AddMonths(1).AddDays(-1));
    }

    private bool KannFreigeben() => Plan is { Vorhanden: true, Status: not PlanStatus.Freigegeben };

    [RelayCommand(CanExecute = nameof(KannFreigeben))]
    private Task Freigeben() => AusfuehrenAsync(async () =>
    {
        var plan = Plan!;
        var text = $"Plan {plan.Titel} freigeben?";
        if (plan.OffeneDienste > 0 || plan.Konflikte > 0)
        {
            text += "\n\nAchtung:";
            if (plan.OffeneDienste > 0) text += $"\n• {Texte.Anzahl(plan.OffeneDienste, "Dienst ist", "Dienste sind")} OFFEN";
            if (plan.Konflikte > 0) text += $"\n• {Texte.Anzahl(plan.Konflikte, "Dienst verstößt", "Dienste verstoßen")} gegen eine harte Regel (⚠)";
            text += "\n\nTrotzdem freigeben?";
        }
        text += "\n\nBei der Freigabe wird der Dienstsaldo festgeschrieben. Danach sind nur noch einzelne Änderungen (Ändern, Ausfall, Tausch) vorgesehen.";
        if (!Dialog.Bestaetigen(text, "Plan freigeben"))
            return;

        var r = await dienstplan.FreigebenAsync(Jahr, Monat);
        if (!r.Erfolg)
        {
            Melde(r.Text, MeldungsArt.Fehler);
            Dialog.Fehler(r.Text, "Freigabe nicht möglich");
            return;
        }
        await LadenInternAsync();
        Melde(r.Text);
    });

    private bool KannExportieren() => HatPlan;

    [RelayCommand(CanExecute = nameof(KannExportieren))]
    private Task Exportieren() => AusfuehrenAsync(async () =>
    {
        if (!IstFreigegeben && !Dialog.Bestaetigen($"Der Plan {MonatsTitel} ist noch nicht freigegeben (Entwurf).\n\nTrotzdem exportieren?", "Entwurf exportieren"))
            return;
        var pfad = Dialog.SpeichernUnter("Excel-Datei (*.xlsx)|*.xlsx", $"Dienstplan_{Jahr}_{Monat:00}.xlsx");
        if (pfad is null) return;
        await auswertung.ExportiereMonatAsync(Jahr, Monat, pfad);
        Melde($"Exportiert: {pfad}");
        if (Dialog.Bestaetigen($"Die Excel-Datei wurde gespeichert:\n{pfad}\n\nJetzt öffnen?", "Export abgeschlossen"))
            Dialog.DateiOeffnen(pfad);
    }, "Export läuft …");

    private static bool KannGynAendern(TagesZeile? tag) => tag?.Gyn is not null;
    private static bool KannGeburtshilfeAendern(TagesZeile? tag) => tag?.Geburtshilfe is not null;
    private static bool KannGynAusfall(TagesZeile? tag) => tag?.Gyn?.PersonId is not null;
    private static bool KannGeburtshilfeAusfall(TagesZeile? tag) => tag?.Geburtshilfe?.PersonId is not null;

    [RelayCommand(CanExecute = nameof(KannGynAendern))]
    private Task GynAendern(TagesZeile? tag) => DienstBearbeiten(tag?.Gyn, ausfall: false);

    [RelayCommand(CanExecute = nameof(KannGeburtshilfeAendern))]
    private Task GeburtshilfeAendern(TagesZeile? tag) => DienstBearbeiten(tag?.Geburtshilfe, ausfall: false);

    [RelayCommand(CanExecute = nameof(KannGynAusfall))]
    private Task GynAusfall(TagesZeile? tag) => DienstBearbeiten(tag?.Gyn, ausfall: true);

    [RelayCommand(CanExecute = nameof(KannGeburtshilfeAusfall))]
    private Task GeburtshilfeAusfall(TagesZeile? tag) => DienstBearbeiten(tag?.Geburtshilfe, ausfall: true);

    /// <summary>Doppelklick/Enter auf eine Dienstzelle (UI-021).</summary>
    public void ZelleOeffnen(TagesZeile? tag, Diensttyp typ)
    {
        var befehl = typ == Diensttyp.Gyn ? GynAendernCommand : GeburtshilfeAendernCommand;
        if (befehl.CanExecute(tag))
            befehl.Execute(tag);
    }

    private Task DienstBearbeiten(DienstDto? dienst, bool ausfall) => AusfuehrenAsync(async () =>
    {
        if (dienst is null) return;
        if (ausfall && dienst.PersonId is null)
        {
            Dialog.Info("Der Dienst ist bereits OFFEN. Verwenden Sie „Ändern“, um eine Person einzutragen.");
            return;
        }

        var vm = new DienstDialogViewModel(dienstplan, Dialog, dienst, ausfall);
        if (Dialog.ZeigeDienstDialog(vm))
        {
            await LadenInternAsync();
            Melde(vm.Ergebnis ?? "Änderung gespeichert.");
        }
    });
}

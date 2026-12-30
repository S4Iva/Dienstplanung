using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.Services;
using Dienstplan.Planning.Fairness;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public sealed record Balken(string Kuerzel, string Wert, double Breite, string Farbe)
{
    public override string ToString() => $"{Kuerzel}: {Wert}";
}

/// <summary>Tabellenzeile mit Ausreißer-Kennzeichnung (UI-037): Symbol statt nur Farbe.</summary>
public sealed record StatistikZeile(PersonJahresStatistik S, string Abweichung, bool Ausreisser)
{
    public override string ToString() => $"{S.Kuerzel}: {S.Gesamt} Dienste, je 100 % Pensum {S.VerhaeltnisZumPensum:0.00} {Abweichung}";
}

public partial class JahresstatistikViewModel(AuswertungService auswertung, IDialogService dialog) : SeitenViewModel(dialog)
{
    private const double MaxBreite = 320;

    /// <summary>Abweichung vom Durchschnitt (je 100 % Pensum), ab der eine Person als Ausreißer markiert wird.</summary>
    public const decimal AusreisserGrenze = 0.15m;

    public override string Titel => "Jahresstatistik";
    public override string Symbol => "\uE9D2";

    [ObservableProperty]
    private int _jahr = DateTime.Today.Year;

    [ObservableProperty]
    private bool _monateAnzeigen;

    [ObservableProperty]
    private bool _ehemaligeAnzeigen;

    [ObservableProperty]
    private string? _durchschnittText;

    public ObservableCollection<StatistikZeile> Statistik { get; } = [];
    public ObservableCollection<Balken> DiensteBalken { get; } = [];
    public ObservableCollection<Balken> WochenendBalken { get; } = [];
    public ObservableCollection<Balken> PensumBalken { get; } = [];

    partial void OnJahrChanged(int value) => _ = LadenAsync();
    partial void OnEhemaligeAnzeigenChanged(bool value) => _ = LadenAsync();

    protected override async Task LadenInternAsync()
    {
        var jahr = Jahr;
        var s = await auswertung.JahresstatistikAsync(jahr, EhemaligeAnzeigen);
        if (jahr != Jahr) return;

        var mitDiensten = s.Where(x => x.Gesamt > 0).ToList();
        var schnitt = mitDiensten.Count == 0 ? 0m : mitDiensten.Average(x => x.VerhaeltnisZumPensum);
        Sammlung.Fuelle(Statistik, s.Select(x => Zeile(x, schnitt)));
        DurchschnittText = mitDiensten.Count == 0 ? null
            : $"Durchschnitt je 100 % Pensum: {schnitt:0.00} Dienste. ▲/▼ = mehr als {AusreisserGrenze:P0} über bzw. unter dem Durchschnitt.";

        Sammlung.Fuelle(DiensteBalken, Erzeuge(s, x => x.Gesamt, x => $"{x.Gesamt} (Gyn {x.Gyn} / Geburtshilfe {x.Geburtshilfe})", "#2E75B6",
            s.Count == 0 ? null : s.Average(x => (double)x.Gesamt)));
        Sammlung.Fuelle(WochenendBalken, Erzeuge(s, x => (double)x.WochenendPunkte, x => $"{x.WochenendPunkte:0.0} Pkt. · {x.Wochenenden} WE · {x.Feiertage} FT", "#548235",
            s.Count == 0 ? null : s.Average(x => (double)x.WochenendPunkte)));
        Sammlung.Fuelle(PensumBalken, Erzeuge(s, x => (double)x.VerhaeltnisZumPensum, x => $"{x.VerhaeltnisZumPensum:0.00} je 100 %", "#BF8F00",
            mitDiensten.Count == 0 ? null : (double)schnitt));
    }

    private static StatistikZeile Zeile(PersonJahresStatistik x, decimal schnitt)
    {
        if (schnitt <= 0 || x.Gesamt == 0)
            return new StatistikZeile(x, string.Empty, false);
        var abw = (x.VerhaeltnisZumPensum - schnitt) / schnitt;
        return abw > AusreisserGrenze ? new StatistikZeile(x, $"▲ +{abw:P0}", true)
            : abw < -AusreisserGrenze ? new StatistikZeile(x, $"▼ {abw:P0}", true)
            : new StatistikZeile(x, "●", false);
    }

    /// <summary>Balken je Person, erster Eintrag ist der Durchschnitt als Vergleichslinie.</summary>
    private static IEnumerable<Balken> Erzeuge(
        IReadOnlyList<PersonJahresStatistik> s, Func<PersonJahresStatistik, double> wert, Func<PersonJahresStatistik, string> text, string farbe, double? durchschnitt)
    {
        var max = s.Count == 0 ? 1 : Math.Max(1, s.Max(wert));
        if (durchschnitt is { } d)
            yield return new Balken("Ø", $"Durchschnitt {d:0.0}", d / max * MaxBreite, "#7F7F7F");
        foreach (var x in s)
            yield return new Balken(x.Kuerzel, text(x), wert(x) / max * MaxBreite, farbe);
    }

    [RelayCommand]
    private Task Exportieren() => AusfuehrenAsync(async () =>
    {
        var pfad = Dialog.SpeichernUnter("Excel-Datei (*.xlsx)|*.xlsx", $"Dienstplan_Jahr_{Jahr}.xlsx");
        if (pfad is null) return;
        await auswertung.ExportiereJahrAsync(Jahr, pfad);
        Melde($"Exportiert: {pfad}");
        if (Dialog.Bestaetigen($"Die Excel-Datei wurde gespeichert:\n{pfad}\n\nJetzt öffnen?", "Export abgeschlossen"))
            Dialog.DateiOeffnen(pfad);
    }, "Export läuft …");
}

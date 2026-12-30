using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public enum MeldungsArt
{
    Erfolg,
    Hinweis,
    Warnung,
    Fehler,
}

/// <summary>Gut sichtbare Rückmeldung oberhalb des Seiteninhalts (UI-011).</summary>
public sealed record Rueckmeldung(string Text, MeldungsArt Art)
{
    public string Symbol => Art switch { MeldungsArt.Erfolg => "✔", MeldungsArt.Fehler => "✖", MeldungsArt.Warnung => "⚠", _ => "ℹ" };
    public override string ToString() => $"{Symbol} {Text}";
}

/// <summary>Basis für alle Navigationsseiten: einheitliches Laden, Busy-Anzeige, Rückmeldungen und Fehlerbehandlung.</summary>
public abstract partial class SeitenViewModel(IDialogService dialog) : ObservableObject
{
    /// <summary>Erfolgsmeldungen verschwinden nach dieser Zeit; Warnungen und Fehler bleiben bis zum Schließen.</summary>
    public static TimeSpan AnzeigeDauer { get; set; } = TimeSpan.FromSeconds(8);

    protected IDialogService Dialog { get; } = dialog;

    public abstract string Titel { get; }
    public abstract string Symbol { get; }

    public override string ToString() => Titel;

    [ObservableProperty]
    private bool _istBeschaeftigt;

    [ObservableProperty]
    private string _beschaeftigtText = "Bitte warten …";

    [ObservableProperty]
    private string? _statusMeldung;

    [ObservableProperty]
    private Rueckmeldung? _rueckmeldung;

    public Task LadenAsync() => AusfuehrenAsync(LadenInternAsync, "Daten werden geladen …");

    protected abstract Task LadenInternAsync();

    /// <summary>Zeigt eine Rückmeldung im oberen Inhaltsbereich und in der Statuszeile.</summary>
    public void Melde(string text, MeldungsArt art = MeldungsArt.Erfolg)
    {
        var r = new Rueckmeldung(text, art);
        Rueckmeldung = r;
        StatusMeldung = text;
        if (art is MeldungsArt.Erfolg or MeldungsArt.Hinweis)
            _ = AusblendenAsync(r);
    }

    private async Task AusblendenAsync(Rueckmeldung r)
    {
        await Task.Delay(AnzeigeDauer);
        if (Rueckmeldung == r)
            Rueckmeldung = null;
    }

    [RelayCommand]
    private void RueckmeldungSchliessen() => Rueckmeldung = null;

    protected async Task AusfuehrenAsync(Func<Task> aktion, string? text = null)
    {
        try
        {
            BeschaeftigtText = text ?? "Bitte warten …";
            IstBeschaeftigt = true;
            await aktion();
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Melde(ex.Message, MeldungsArt.Fehler);
            Dialog.Fehler(ex.Message);
        }
        finally
        {
            IstBeschaeftigt = false;
        }
    }

    /// <summary>Nach einer Wiederherstellung: zwischengespeicherte Anzeigen verwerfen (UI-017).</summary>
    public virtual void Zuruecksetzen()
    {
        Rueckmeldung = null;
        StatusMeldung = null;
    }

    protected static int AktuellesJahr => DateTime.Today.Year;

    public const int ErstesJahr = 2024;
    public const int LetztesJahr = 2035;

    /// <summary>Gemeinsamer Jahresbereich für Monatsplanung, Kalender, Feiertage, Statistik und Abwesenheiten.</summary>
    public static IReadOnlyList<int> Jahre { get; } =
        Enumerable.Range(ErstesJahr, LetztesJahr - ErstesJahr + 1).ToList();
}

internal static class Sammlung
{
    public static void Fuelle<T>(System.Collections.ObjectModel.ObservableCollection<T> ziel, IEnumerable<T> quelle)
    {
        ziel.Clear();
        foreach (var x in quelle) ziel.Add(x);
    }
}

using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Services;

public interface IDialogService
{
    bool Bestaetigen(string text, string titel = "Bitte bestätigen");

    /// <summary>Ja / Nein / Abbrechen. null = Abbrechen.</summary>
    bool? JaNeinAbbrechen(string text, string titel = "Bitte wählen");

    void Info(string text, string titel = "Hinweis");
    void Fehler(string text, string titel = "Fehler");
    string? SpeichernUnter(string filter, string dateiname);
    string? Oeffnen(string filter, string? verzeichnis = null);

    /// <summary>Öffnet eine Datei mit dem zugeordneten Programm (z. B. Excel).</summary>
    void DateiOeffnen(string pfad);

    bool ZeigeDienstDialog(DienstDialogViewModel vm);
    bool ZeigeTagDialog(TagDialogViewModel vm);
}

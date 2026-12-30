using System.Diagnostics;
using System.Windows;
using Dienstplan.WPF.ViewModels;
using Dienstplan.WPF.Views;
using Microsoft.Win32;

namespace Dienstplan.WPF.Services;

public sealed class DialogService : IDialogService
{
    private static Window? Besitzer =>
        System.Windows.Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive)
        ?? System.Windows.Application.Current?.MainWindow;

    public bool Bestaetigen(string text, string titel = "Bitte bestätigen") =>
        MessageBox.Show(Besitzer!, text, titel, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public bool? JaNeinAbbrechen(string text, string titel = "Bitte wählen") =>
        MessageBox.Show(Besitzer!, text, titel, MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Cancel) switch
        {
            MessageBoxResult.Yes => true,
            MessageBoxResult.No => false,
            _ => null,
        };

    public void Info(string text, string titel = "Hinweis") =>
        MessageBox.Show(Besitzer!, text, titel, MessageBoxButton.OK, MessageBoxImage.Information);

    public void Fehler(string text, string titel = "Fehler") =>
        MessageBox.Show(Besitzer!, text, titel, MessageBoxButton.OK, MessageBoxImage.Warning);

    public string? SpeichernUnter(string filter, string dateiname)
    {
        var d = new SaveFileDialog { Filter = filter, FileName = dateiname, AddExtension = true };
        return d.ShowDialog(Besitzer) == true ? d.FileName : null;
    }

    public string? Oeffnen(string filter, string? verzeichnis = null)
    {
        var d = new OpenFileDialog { Filter = filter, InitialDirectory = verzeichnis ?? string.Empty };
        return d.ShowDialog(Besitzer) == true ? d.FileName : null;
    }

    public void DateiOeffnen(string pfad)
    {
        try
        {
            Process.Start(new ProcessStartInfo(pfad) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            FehlerProtokoll.Schreibe(ex);
            Fehler($"Die Datei konnte nicht geöffnet werden:\n{pfad}\n\n{ex.Message}");
        }
    }

    public bool ZeigeTagDialog(TagDialogViewModel vm)
    {
        var fenster = new TagDialog { DataContext = vm, Owner = Besitzer };
        vm.SchliessenAngefordert += (_, ergebnis) => fenster.DialogResult = ergebnis;
        _ = vm.LadenAsync();
        return fenster.ShowDialog() == true;
    }

    public bool ZeigeDienstDialog(DienstDialogViewModel vm)
    {
        var fenster = new DienstDialog { DataContext = vm, Owner = Besitzer };
        vm.SchliessenAngefordert += (_, ergebnis) => fenster.DialogResult = ergebnis;
        _ = vm.LadenAsync();
        return fenster.ShowDialog() == true;
    }
}

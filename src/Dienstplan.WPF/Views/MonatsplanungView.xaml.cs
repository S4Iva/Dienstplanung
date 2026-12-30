using System.Windows.Controls;
using System.Windows.Input;
using Dienstplan.Domain.Enums;
using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Views;

public partial class MonatsplanungView : UserControl
{
    public MonatsplanungView() => InitializeComponent();

    /// <summary>UI-021: Enter öffnet den Dienst der aktuellen Spalte (Standard: Gyn).</summary>
    private void Tabelle_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || DataContext is not MonatsplanungViewModel vm || sender is not DataGrid grid)
            return;
        var typ = grid.CurrentColumn?.Header as string == "Geburtshilfe" ? Diensttyp.Geburtshilfe : Diensttyp.Gyn;
        vm.ZelleOeffnen(grid.SelectedItem as Application.DTOs.TagesZeile, typ);
        e.Handled = true;
    }
}

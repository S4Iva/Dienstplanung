using System.Windows.Controls;
using System.Windows;
using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Views;

public partial class EinstellungenView : UserControl
{
    public EinstellungenView() => InitializeComponent();

    private void EigenesPasswortGeaendert(object sender, RoutedEventArgs e)
    {
        if (DataContext is EinstellungenViewModel vm)
            vm.EigenesPasswort = EigenesPasswortBox.Password;
    }

    private void EigenesPasswortWiederholtGeaendert(object sender, RoutedEventArgs e)
    {
        if (DataContext is EinstellungenViewModel vm)
            vm.EigenesPasswortWiederholt = EigenesPasswortWiederholtBox.Password;
    }

    private void BenutzerPasswortGeaendert(object sender, RoutedEventArgs e)
    {
        if (DataContext is EinstellungenViewModel vm)
            vm.BenutzerPasswort = BenutzerPasswortBox.Password;
    }

    private void BenutzerPasswortWiederholtGeaendert(object sender, RoutedEventArgs e)
    {
        if (DataContext is EinstellungenViewModel vm)
            vm.BenutzerPasswortWiederholt = BenutzerPasswortWiederholtBox.Password;
    }
}

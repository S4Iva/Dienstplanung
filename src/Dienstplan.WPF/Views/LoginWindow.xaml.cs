using System.Windows;
using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Views;

public partial class LoginWindow : Window
{
    public LoginWindow(LoginViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.SchliessenAngefordert += (_, erfolg) => DialogResult = erfolg;
        Loaded += (_, _) => Focus();
    }

    private async void Anmelden(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
            await vm.AnmeldenCommand.ExecuteAsync(Passwort.Password);
    }

    private void Beenden(object sender, RoutedEventArgs e) => Close();
}

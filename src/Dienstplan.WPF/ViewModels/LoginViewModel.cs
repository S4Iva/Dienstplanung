using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.Services;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

public partial class LoginViewModel(BenutzerService benutzer) : ObservableObject
{
    public event EventHandler<bool>? SchliessenAngefordert;

    [ObservableProperty]
    private string _benutzername = "Emilie";

    [ObservableProperty]
    private string? _meldung;

    [RelayCommand]
    private async Task Anmelden(string? passwort)
    {
        Meldung = null;
        var r = await benutzer.AnmeldenAsync(Benutzername, passwort ?? string.Empty);
        if (!r.Erfolg)
        {
            Meldung = r.Text;
            return;
        }
        SchliessenAngefordert?.Invoke(this, true);
    }
}

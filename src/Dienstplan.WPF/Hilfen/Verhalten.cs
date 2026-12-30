using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace Dienstplan.WPF.Hilfen;

/// <summary>UI-030: Ungültige Datumseingaben im DatePicker nicht still verwerfen, sondern an das ViewModel melden.</summary>
public static class DatumsPruefung
{
    public static readonly DependencyProperty FehlerBefehlProperty = DependencyProperty.RegisterAttached(
        "FehlerBefehl", typeof(ICommand), typeof(DatumsPruefung), new PropertyMetadata(null, BeiAenderung));

    public static ICommand? GetFehlerBefehl(DependencyObject d) => (ICommand?)d.GetValue(FehlerBefehlProperty);
    public static void SetFehlerBefehl(DependencyObject d, ICommand? value) => d.SetValue(FehlerBefehlProperty, value);

    private static void BeiAenderung(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not DatePicker dp) return;
        dp.DateValidationError -= BeiFehler;
        if (e.NewValue is not null)
            dp.DateValidationError += BeiFehler;
    }

    private static void BeiFehler(object? sender, DatePickerDateValidationErrorEventArgs e)
    {
        e.ThrowException = false;
        if (sender is DatePicker dp && GetFehlerBefehl(dp) is { } befehl && befehl.CanExecute(e.Text))
            befehl.Execute(e.Text);
    }
}

/// <summary>Rein dekoratives Symbol (z. B. Navigationsglyphe), das Screenreader nicht vorlesen (UI-012).</summary>
public sealed class DekoSymbol : TextBlock
{
    protected override AutomationPeer OnCreateAutomationPeer() => null!;
}

/// <summary>Stellt den DataContext für Elemente außerhalb des visuellen Baums bereit (z. B. DataGrid-Spalten).</summary>
public sealed class BindingProxy : Freezable
{
    public static readonly DependencyProperty DatenProperty =
        DependencyProperty.Register(nameof(Daten), typeof(object), typeof(BindingProxy));

    public object? Daten
    {
        get => GetValue(DatenProperty);
        set => SetValue(DatenProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new BindingProxy();
}

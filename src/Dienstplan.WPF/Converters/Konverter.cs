using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Dienstplan.Application.DTOs;
using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Converters;

public sealed class BoolZuSichtbarkeit : IValueConverter
{
    public bool Umkehren { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value is true) ^ Umkehren ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value is Visibility.Visible) ^ Umkehren;
}

public sealed class AnzahlZuSichtbarkeit : IValueConverter
{
    public bool Umkehren { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value is int n && n > 0) ^ Umkehren ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class NullZuSichtbarkeit : IValueConverter
{
    public bool Umkehren { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (value is null or "") ^ Umkehren ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Hintergrund einer Tageszeile: Feiertag, Wochenende oder normal.</summary>
public sealed class TagZuHintergrund : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        TagesZeile { IstFeiertag: true } => Farben.Feiertag,
        TagesZeile { IstWochenende: true } => Farben.Wochenende,
        _ => Brushes.Transparent,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Hintergrund einer Dienstzelle: OFFEN, manuell geändert oder normal.</summary>
public sealed class DienstZuHintergrund : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        DienstDto { HatKonflikt: true } => Farben.Konflikt,
        DienstDto { IstOffen: true } => Farben.Offen,
        DienstDto { ManuellGeaendert: true } => Farben.Manuell,
        _ => Brushes.Transparent,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class TextZuPinsel : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string s ? new BrushConverter().ConvertFromString(s) ?? Brushes.Gray : Brushes.Gray;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public static class Farben
{
    public static readonly SolidColorBrush Wochenende = Einfrieren("#DDEBF7");
    public static readonly SolidColorBrush Feiertag = Einfrieren("#FFF2CC");
    public static readonly SolidColorBrush Offen = Einfrieren("#F8CBAD");
    public static readonly SolidColorBrush Manuell = Einfrieren("#E2D5F3");
    public static readonly SolidColorBrush Konflikt = Einfrieren("#FF9E9E");
    public static readonly SolidColorBrush Erfolg = Einfrieren("#E2EFDA");
    public static readonly SolidColorBrush ErfolgRahmen = Einfrieren("#548235");
    public static readonly SolidColorBrush Hinweis = Einfrieren("#DDEBF7");
    public static readonly SolidColorBrush HinweisRahmen = Einfrieren("#2E75B6");
    public static readonly SolidColorBrush Warnung = Einfrieren("#FFF2CC");
    public static readonly SolidColorBrush WarnungRahmen = Einfrieren("#9C5700");
    public static readonly SolidColorBrush FehlerHintergrund = Einfrieren("#FCE4E4");
    public static readonly SolidColorBrush OffenRahmen = Einfrieren("#C00000");
    public static readonly SolidColorBrush FeiertagRahmen = Einfrieren("#E6CF7A");
    public static readonly SolidColorBrush Gitter = Einfrieren("#DDE3EC");

    private static SolidColorBrush Einfrieren(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }
}

/// <summary>Kalenderzelle: Feiertage leicht gelb, Wochenenden hellblau, sonst weiß.</summary>
public sealed class KalenderTagZuHintergrund : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        KalenderTagDto { IstFeiertag: true } => Farben.Feiertag,
        KalenderTagDto { IstWochenende: true } => Farben.Wochenende,
        KalenderTagDto => Brushes.White,
        _ => Brushes.Transparent,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class KalenderTagZuRahmen : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        KalenderTagDto { HatOffene: true } => Farben.OffenRahmen,
        KalenderTagDto { HatKonflikt: true } => Farben.OffenRahmen,
        KalenderTagDto { IstFeiertag: true } => Farben.FeiertagRahmen,
        _ => Farben.Gitter,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class KalenderTagZuRahmenDicke : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is KalenderTagDto { HatOffene: true } or KalenderTagDto { HatKonflikt: true } ? new Thickness(2) : new Thickness(1);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Hintergrund der Rückmeldeleiste (UI-011).</summary>
public sealed class MeldungZuHintergrund : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        MeldungsArt.Erfolg => Farben.Erfolg,
        MeldungsArt.Warnung => Farben.Warnung,
        MeldungsArt.Fehler => Farben.FehlerHintergrund,
        _ => Farben.Hinweis,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class MeldungZuRahmen : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        MeldungsArt.Erfolg => Farben.ErfolgRahmen,
        MeldungsArt.Warnung => Farben.WarnungRahmen,
        MeldungsArt.Fehler => Farben.OffenRahmen,
        _ => Farben.HinweisRahmen,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

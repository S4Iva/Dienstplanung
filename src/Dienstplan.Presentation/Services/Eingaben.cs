namespace Dienstplan.WPF.Services;

/// <summary>Prüfung von Texteingaben, damit nie ein anderer als der angezeigte Wert gespeichert wird (UI-009).</summary>
public static class Eingaben
{
    public static readonly string PensumFehler = $"Bitte eine ganze Zahl zwischen 1 und 100 eingeben.";

    /// <returns>Fehlertext oder null, wenn die Eingabe gültig ist.</returns>
    public static string? PruefePensum(string? text, out int wert)
    {
        wert = 0;
        var t = text?.Trim().TrimEnd('%').Trim();
        if (string.IsNullOrEmpty(t) || !t.All(char.IsAsciiDigit) || !int.TryParse(t, out wert) || wert is < 1 or > Domain.Entities.Person.MaxPensumProzent)
            return PensumFehler;
        return null;
    }
}

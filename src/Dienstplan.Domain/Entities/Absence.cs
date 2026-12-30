using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Entities;

/// <summary>Abwesenheit oder Wunsch. Bemerkung ist neutral – keine medizinischen Angaben.</summary>
public class Absence
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public Person? Person { get; set; }
    public DateOnly Von { get; set; }
    public DateOnly Bis { get; set; }
    public AbwesenheitsTyp Typ { get; set; }
    public string? Bemerkung { get; set; }

    public bool Umfasst(DateOnly datum) => datum >= Von && datum <= Bis;

    /// <summary>Sperrt die Person und mindert die verfügbaren Tage (Soll, Monatsmaximum). Frei-Wünsche zählen nicht dazu.</summary>
    public bool IstSperrend => IstSperrenderTyp(Typ);

    public static bool IstSperrenderTyp(AbwesenheitsTyp typ) =>
        typ is AbwesenheitsTyp.Urlaub or AbwesenheitsTyp.Ausfall or AbwesenheitsTyp.Elternzeit
            or AbwesenheitsTyp.FZA or AbwesenheitsTyp.Fortbildung;

    public static string Bezeichnung(AbwesenheitsTyp typ) => typ switch
    {
        AbwesenheitsTyp.Urlaub => "Urlaub",
        AbwesenheitsTyp.Ausfall => "Ausfall (nicht verfügbar)",
        AbwesenheitsTyp.FreiWunsch => "Frei-Wunsch",
        AbwesenheitsTyp.Dienstwunsch => "Dienstwunsch",
        AbwesenheitsTyp.Elternzeit => "Elternzeit",
        AbwesenheitsTyp.FZA => "FZA (Freizeitausgleich)",
        AbwesenheitsTyp.Fortbildung => "Fortbildung",
        _ => typ.ToString(),
    };

    public IReadOnlyList<string> Validiere()
    {
        var fehler = new List<string>();
        if (Bis < Von)
            fehler.Add("Das Enddatum darf nicht vor dem Startdatum liegen.");
        if (PersonId <= 0)
            fehler.Add("Es muss eine Person ausgewählt werden.");
        if (Bemerkung is { Length: > 200 })
            fehler.Add("Die Bemerkung darf höchstens 200 Zeichen lang sein.");
        return fehler;
    }
}

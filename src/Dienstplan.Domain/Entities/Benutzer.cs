using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Entities;

public class Benutzer
{
    public int Id { get; set; }
    public string Benutzername { get; set; } = string.Empty;
    public string PasswortHash { get; set; } = string.Empty;
    public string PasswortSalt { get; set; } = string.Empty;
    public BenutzerRolle Rolle { get; set; } = BenutzerRolle.Planer;
    public bool Aktiv { get; set; } = true;
    public DateTime ErstelltAm { get; set; }
    public DateTime? GeaendertAm { get; set; }

    public IReadOnlyList<string> Validiere()
    {
        var fehler = new List<string>();
        if (string.IsNullOrWhiteSpace(Benutzername))
            fehler.Add("Der Benutzername darf nicht leer sein.");
        if (Benutzername.Length is < 2 or > 50)
            fehler.Add("Der Benutzername muss 2–50 Zeichen lang sein.");
        return fehler;
    }
}

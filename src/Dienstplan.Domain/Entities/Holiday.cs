namespace Dienstplan.Domain.Entities;

public class Holiday
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public string Bezeichnung { get; set; } = string.Empty;
    public bool Aktiv { get; set; } = true;
}

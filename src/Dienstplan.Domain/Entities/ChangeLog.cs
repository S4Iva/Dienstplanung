using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Entities;

public class ChangeLog
{
    public int Id { get; set; }
    public DateTime Datum { get; set; }
    public int? DutyId { get; set; }
    public Duty? Duty { get; set; }
    public int? AltePersonId { get; set; }
    public int? NeuePersonId { get; set; }
    public AenderungsAktion Aktion { get; set; }
    public string? Begruendung { get; set; }
    public string? Regelwarnungen { get; set; }
    public string? BestaetigteAusnahmen { get; set; }
    public string? Benutzername { get; set; }
}

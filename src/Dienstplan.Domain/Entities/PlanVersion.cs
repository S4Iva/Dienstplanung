using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Entities;

public class PlanVersion
{
    public int Id { get; set; }
    public int Jahr { get; set; }
    public int Monat { get; set; }
    public int Seed { get; set; }
    public DateTime ErstelltAm { get; set; }
    public PlanStatus Status { get; set; } = PlanStatus.Entwurf;
    public List<Duty> Duties { get; set; } = [];
}

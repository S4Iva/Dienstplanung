using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Entities;

public class Duty
{
    public int Id { get; set; }
    public DateOnly Datum { get; set; }
    public Diensttyp Diensttyp { get; set; }
    public int? PersonId { get; set; }
    public Person? Person { get; set; }
    public DienstStatus Status { get; set; }
    public int PlanVersionId { get; set; }
    public PlanVersion? PlanVersion { get; set; }
    public bool ManuellGeaendert { get; set; }

    /// <summary>Nachvollziehbarer Grund, falls der Dienst OFFEN ist.</summary>
    public string? OffenGrund { get; set; }
}

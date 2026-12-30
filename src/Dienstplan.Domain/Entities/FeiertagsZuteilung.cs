using Dienstplan.Domain.Enums;

namespace Dienstplan.Domain.Entities;

/// <summary>
/// §28 Vorab-Zuteilung eines Feiertagsdienstes zu Jahresbeginn.
/// Die Monatsplanung übernimmt sie als Vorgabe, solange keine harte Regel verletzt wird.
/// </summary>
public class FeiertagsZuteilung
{
    public int Id { get; set; }
    public int Jahr { get; set; }
    public DateOnly Datum { get; set; }
    public Diensttyp Diensttyp { get; set; }
    public int PersonId { get; set; }
    public Person? Person { get; set; }
    public int Seed { get; set; }
    public DateTime ErstelltAm { get; set; }
}

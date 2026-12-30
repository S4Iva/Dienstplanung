namespace Dienstplan.Domain.Entities;

/// <summary>
/// §31.3: Festgeschriebener, kumulierter Saldo-Stand (Soll, Dienste) einer Person für alle Monate,
/// deren Plandaten nach Ablauf der Aufbewahrungsfrist gelöscht wurden. Der Saldo ändert sich durch die Löschung nicht.
/// </summary>
public class SaldoUebertrag
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public Person? Person { get; set; }

    /// <summary>Erster Monat (Jahr × 12 + Monat), der nicht mehr im Übertrag enthalten ist.</summary>
    public int BisSchluessel { get; set; }

    public decimal Soll { get; set; }
    public int Dienste { get; set; }
    public DateTime FestgeschriebenAm { get; set; }
}

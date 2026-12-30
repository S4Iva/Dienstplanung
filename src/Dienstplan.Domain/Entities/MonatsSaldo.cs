namespace Dienstplan.Domain.Entities;

/// <summary>
/// Festgeschriebene Monatswerte einer Person (bei Freigabe des Monatsplans).
/// Sichert die Nachvollziehbarkeit, auch wenn sich Pensum oder Stammdaten später ändern.
/// </summary>
public class MonatsSaldo
{
    public int Id { get; set; }
    public int PersonId { get; set; }
    public Person? Person { get; set; }
    public int Jahr { get; set; }
    public int Monat { get; set; }
    public int PensumProzent { get; set; }
    public int TageImMonat { get; set; }
    public int VerfuegbareTage { get; set; }
    /// <summary>Gewicht = Pensum × verfügbare Tage.</summary>
    public decimal Gewicht { get; set; }

    /// <summary>Summe der Gewichte aller aktiven Personen im Monat.</summary>
    public decimal SummeGewichte { get; set; }

    /// <summary>Zu verteilende Dienste im Monat (2 × Tage).</summary>
    public int DiensteGesamt { get; set; }

    /// <summary>Anteiliges Soll = DiensteGesamt × Gewicht / SummeGewichte.</summary>
    public decimal Soll { get; set; }
    public int Dienste { get; set; }
    public DateTime FestgeschriebenAm { get; set; }

    public decimal Saldo => Dienste - Soll;
}

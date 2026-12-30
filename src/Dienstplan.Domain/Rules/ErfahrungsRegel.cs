namespace Dienstplan.Domain.Rules;

/// <summary>§4 / §31.2: Erfahrung je Fachbereich als Häkchen („erfahren in Gyn“ / „erfahren in Geburtshilfe“).</summary>
public static class ErfahrungsRegel
{
    /// <summary>Zwei Personen dürfen nicht beide unerfahren sein. Eine fehlende Partnerperson zählt nicht als erfahren.</summary>
    public static bool PaarungZulaessig(bool gynErfahren, bool geburtshilfeErfahren) => gynErfahren || geburtshilfeErfahren;
}

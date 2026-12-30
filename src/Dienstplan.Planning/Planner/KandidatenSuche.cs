using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Planning.Planner;

public sealed record KandidatenErgebnis(
    IReadOnlyList<KandidatenBewertung> Kandidaten,
    IReadOnlyDictionary<RegelCode, int> Ausschluesse)
{
    public string AusschlussText()
    {
        if (Ausschluesse.Count == 0)
            return "keine aktive Person vorhanden";
        return string.Join(", ", Ausschluesse.OrderByDescending(kv => kv.Value).Select(kv => $"{RegelText(kv.Key)}: {kv.Value}"));
    }

    public static string RegelText(RegelCode code) => code switch
    {
        RegelCode.Inaktiv => "deaktiviert",
        RegelCode.Beschaeftigung => "nicht beschäftigt",
        RegelCode.Wochentag => "Wochentagsregel",
        RegelCode.Qualifikation => "nicht qualifiziert",
        RegelCode.Urlaub => "Urlaub",
        RegelCode.Ausfall => "Ausfall",
        RegelCode.Abwesenheit => "Elternzeit/FZA/Fortbildung",
        RegelCode.DoppelterDienstAmTag => "bereits im anderen Dienst",
        RegelCode.Ruhetag => "Ruhetag",
        RegelCode.Folgewochenende => "Folgewochenende",
        RegelCode.Erfahrung => "Erfahrungsregel",
        _ => code.ToString(),
    };
}

/// <summary>Ermittelt alle Personen, die einen Slot ohne Verletzung harter Regeln übernehmen können, sortiert nach Eignung.</summary>
public static class KandidatenSuche
{
    /// <param name="ctx">Kontext, in dem der Slot frei ist.</param>
    public static KandidatenErgebnis Finde(PlanungsKontext ctx, DienstSlot slot, IRandomProvider zufall, ISet<int>? ausgeschlossen = null)
    {
        var kandidaten = new List<KandidatenBewertung>();
        var ausschluesse = new Dictionary<RegelCode, int>();

        foreach (var p in ctx.Personen.Where(p => p.Aktiv).OrderBy(p => p.Id))
        {
            if (ausgeschlossen?.Contains(p.Id) == true)
            {
                Zaehle(ausschluesse, RegelCode.Ausfall);
                continue;
            }

            var verstoesse = HarteRegeln.PruefePerson(ctx, p, slot);
            if (verstoesse.Count > 0)
            {
                Zaehle(ausschluesse, verstoesse[0].Code);
                continue;
            }

            kandidaten.Add(KandidatenBewertung.Erstelle(ctx, p, slot, zufall));
        }

        kandidaten.Sort(KandidatenVergleicher.Instanz);
        return new KandidatenErgebnis(kandidaten, ausschluesse);
    }

    private static void Zaehle(Dictionary<RegelCode, int> d, RegelCode c) => d[c] = d.GetValueOrDefault(c) + 1;
}

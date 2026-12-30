using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Tests.Hilfen;

/// <summary>Unabhängige Prüfung aller harten Regeln auf einem fertigen Plan (inkl. Vorgeschichte).</summary>
public static class PlanPruefer
{
    public static List<string> HarteVerstoesse(PlanungsEingabe e, PlanungsErgebnis r)
    {
        var fehler = new List<string>();
        var personen = e.Personen.ToDictionary(p => p.Id);
        var alle = e.BestehendeDienste.Concat(r.AlsEintraege()).Where(d => d.PersonId.HasValue).ToList();

        foreach (var d in r.Dienste.Where(d => d.PersonId.HasValue && !d.Fixiert))
        {
            var p = personen[d.PersonId!.Value];
            if (!p.Aktiv) fehler.Add($"{d.Datum} inaktiv {p.Kuerzel}");
            if (!p.IstQualifiziert(d.Typ)) fehler.Add($"{d.Datum} nicht qualifiziert {p.Kuerzel}");
            if (e.Abwesenheiten.Any(a => a.PersonId == p.Id && a.IstSperrend && a.Umfasst(d.Datum)))
                fehler.Add($"{d.Datum} abwesend {p.Kuerzel}");
        }

        foreach (var tag in r.Dienste.GroupBy(d => d.Datum))
        {
            var gyn = tag.Single(d => d.Typ == Diensttyp.Gyn).PersonId is { } g ? personen[g] : null;
            var gh = tag.Single(d => d.Typ == Diensttyp.Geburtshilfe).PersonId is { } h ? personen[h] : null;
            if (gyn is not null && gyn == gh) fehler.Add($"{tag.Key} doppelt {gyn.Kuerzel}");
            if (gyn is not null && !gyn.IstErfahren(Diensttyp.Gyn) && !(gh?.IstErfahren(Diensttyp.Geburtshilfe) ?? false))
                fehler.Add($"{tag.Key} Erfahrung Gyn {gyn.Kuerzel}");
            if (gh is not null && !gh.IstErfahren(Diensttyp.Geburtshilfe) && !(gyn?.IstErfahren(Diensttyp.Gyn) ?? false))
                fehler.Add($"{tag.Key} Erfahrung GH {gh.Kuerzel}");
        }

        foreach (var gruppe in alle.GroupBy(d => d.PersonId!.Value))
        {
            var tage = gruppe.Select(d => d.Datum).Distinct().OrderBy(d => d).ToList();
            for (var i = 1; i < tage.Count; i++)
                if (tage[i].DayNumber - tage[i - 1].DayNumber < 2)
                    fehler.Add($"Ruhetag verletzt P{gruppe.Key} {tage[i - 1]}/{tage[i]}");

            var wochenenden = tage.Select(WochenendRegel.WochenendStart).Where(s => s.HasValue).Select(s => s!.Value).ToHashSet();
            foreach (var w in wochenenden.Where(w => wochenenden.Contains(w.AddDays(7))))
                fehler.Add($"Folgewochenende verletzt P{gruppe.Key} {w}/{w.AddDays(7)}");
        }

        return fehler;
    }
}

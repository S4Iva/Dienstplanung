using System.Diagnostics;
using Dienstplan.Planning.Planner;
using Dienstplan.Tests.Hilfen;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Planning;

public class PerformanceTests
{
    [Fact]
    public void GanzesJahrMitGrossemTeamWirdZuegigUndRegelkonformGeplant()
    {
        var team = Enumerable.Range(1, 40).Select(i => P(i, pensum: i % 4 == 0 ? 50 : 100, erfGyn: i % 5 >= 2, erfGh: (i + 2) % 5 >= 2)).ToList();
        var historie = new List<DienstEintrag>();
        var uhr = Stopwatch.StartNew();

        for (var monat = 1; monat <= 12; monat++)
        {
            var e = Eingabe(2027, monat, team, bestehende: historie.ToList(), seed: monat);
            var r = Plane(e);
            Assert.Empty(PlanPruefer.HarteVerstoesse(e, r));
            historie.AddRange(r.AlsEintraege().Where(d => d.PersonId.HasValue));
        }

        uhr.Stop();

        // §27: Anteil der Freitagsdienste, deren Person auch am Sonntag desselben Wochenendes Dienst hat.
        var tage = historie.ToLookup(d => d.PersonId!.Value, d => d.Datum);
        var freitage = historie.Where(d => d.Datum.DayOfWeek == DayOfWeek.Friday && d.Datum.Month < 12).ToList();
        var gekoppelt = freitage.Count(d => tage[d.PersonId!.Value].Contains(d.Datum.AddDays(2)));
        Assert.True(gekoppelt >= freitage.Count * 0.9, $"Kopplung {gekoppelt}/{freitage.Count}");

        // §30: keine drei Dienste im 2-Tage-Takt bei ausreichendem Team.
        Assert.All(historie.GroupBy(d => d.PersonId!.Value), g =>
        {
            var t = g.Select(d => d.Datum).ToHashSet();
            Assert.DoesNotContain(t, x => t.Contains(x.AddDays(2)) && t.Contains(x.AddDays(4)));
        });
        Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(20), $"Jahresplanung dauerte {uhr.Elapsed.TotalSeconds:0.0} s");

        // Jahresausgleich: Dienste je 100 % Pensum liegen eng beieinander.
        var jeVollzeit = historie.GroupBy(d => d.PersonId!.Value)
            .Select(g => g.Count() / (team.Single(p => p.Id == g.Key).PensumProzent / 100.0)).ToList();
        Assert.True(jeVollzeit.Max() - jeVollzeit.Min() <= 8, $"Spannweite {jeVollzeit.Min():0.0}–{jeVollzeit.Max():0.0}");
    }
}

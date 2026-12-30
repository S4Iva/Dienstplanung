using Dienstplan.Planning.Planner;

namespace Dienstplan.Planning.Rules;

/// <summary>
/// §30 Weiche Regel: keine drei Dienste in Folge im 2-Tage-Takt (Dienst – frei – Dienst – frei – Dienst).
/// Ergänzt die harte Ruhetag-Regel (§9), die aufeinanderfolgende Tage bereits ausschließt.
/// </summary>
public static class DreiInFolge
{
    /// <summary>Würde ein Dienst am <paramref name="datum"/> (plus optional weiterer angenommener Tage) eine Dreierfolge bilden?</summary>
    public static bool Verletzt(PlanungsKontext ctx, int personId, DateOnly datum, params DateOnly[] zusaetzlich)
    {
        bool Hat(DateOnly d) => d == datum || zusaetzlich.Contains(d) || ctx.HatDienst(personId, d);

        foreach (var tag in zusaetzlich.Append(datum))
        {
            if ((Hat(tag.AddDays(-4)) && Hat(tag.AddDays(-2)))
                || (Hat(tag.AddDays(-2)) && Hat(tag.AddDays(2)))
                || (Hat(tag.AddDays(2)) && Hat(tag.AddDays(4))))
                return true;
        }
        return false;
    }
}

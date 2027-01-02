using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Planning.Rules;

/// <summary>Weiche Regeln (§12, §15). Erzeugen Warnungen, die bestätigt werden können.</summary>
public static class WeicheRegeln
{
    /// <summary>Toleranz über dem Durchschnitt, ab der eine Verteilung als ungleichmäßig gilt.</summary>
    public const decimal FairnessToleranz = 1.0m;

    /// <summary>Prüft, welche weichen Regeln eine (zusätzliche) Zuweisung verletzen würde. Der Slot muss im Kontext frei sein.</summary>
    public static List<RegelVerstoss> Pruefe(PlanungsKontext ctx, Person person, DienstSlot slot)
    {
        var v = new List<RegelVerstoss>();
        var d = slot.Datum;

        var monatsDienste = Belastung.DiensteImMonat(ctx, person.Id, d.Year, d.Month);
        var maximum = SaldoRechner.Monatsmaximum(ctx, person, d.Year, d.Month);
        if (monatsDienste + 1 > maximum && !SaldoRechner.ZusatzdienstFrei(ctx, person, d))
            v.Add(new(RegelCode.Monatsmaximum, RegelSchwere.Weich,
                $"{person.Kuerzel}: Monatsmaximum ({maximum}) wird mit {DiensteText(monatsDienste + 1)} überschritten (freier Zusatzdienst des Quartals bereits genutzt)."));

        if (DreiInFolge.Verletzt(ctx, person.Id, d))
            v.Add(new(RegelCode.DreiInFolge, RegelSchwere.Weich,
                $"{person.Kuerzel}: drei Dienste in Folge im 2-Tage-Takt (z. B. Mo–Mi–Fr) um den {d:dd.MM.yyyy}."));

        if (ctx.HatAbwesenheit(person.Id, d, AbwesenheitsTyp.FreiWunsch))
            v.Add(new(RegelCode.FreiWunsch, RegelSchwere.Weich, $"{person.Kuerzel}: Frei-Wunsch am {d:dd.MM.yyyy} wird übergangen."));

        if (WochenendRegel.IstWochenende(d))
        {
            var punkteMonat = Belastung.WochenendPunkteImMonat(ctx, person.Id, d.Year, d.Month) + WochenendRegel.Punkte(d);
            if (punkteMonat > WochenendRegel.Kontingent(person.PensumProzent))
                v.Add(new(RegelCode.Wochenendkontingent, RegelSchwere.Weich,
                    $"{person.Kuerzel}: Wochenendkontingent ({WochenendRegel.KontingentPunkte} Punkte) wird mit {punkteMonat} Punkten überschritten."));

            var vergleich = Vergleichsgruppe(ctx, slot.Typ).ToList();
            if (vergleich.Count > 0)
            {
                var schnitt = vergleich.Average(p => Belastung.WochenendPunkteImJahr(ctx, p.Id, d.Year));
                var eigene = Belastung.WochenendPunkteImJahr(ctx, person.Id, d.Year) + WochenendRegel.Punkte(d);
                if (eigene > schnitt + FairnessToleranz)
                    v.Add(new(RegelCode.Wochenendfairness, RegelSchwere.Weich,
                        $"{person.Kuerzel}: Ungleichmäßige Wochenendverteilung ({eigene} Punkte, Durchschnitt {schnitt:0.0})."));
            }
        }

        if (ctx.IstFeiertag(d))
        {
            var vergleich = Vergleichsgruppe(ctx, slot.Typ).ToList();
            if (vergleich.Count > 0)
            {
                var schnitt = (decimal)vergleich.Average(p => Belastung.FeiertagsdiensteImJahr(ctx, p.Id, d.Year));
                var eigene = Belastung.FeiertagsdiensteImJahr(ctx, person.Id, d.Year) + 1;
                if (eigene > schnitt + FairnessToleranz)
                    v.Add(new(RegelCode.Feiertagsfairness, RegelSchwere.Weich,
                        $"{person.Kuerzel}: Ungleichmäßige Feiertagsverteilung ({eigene} Feiertagsdienste, Durchschnitt {schnitt:0.0})."));
            }
        }

        return v;
    }

    /// <summary>Korrekte Einzahl/Mehrzahl im Dativ: „mit 1 Dienst“, „mit 2 Diensten“.</summary>
    public static string DiensteText(int anzahl) => anzahl == 1 ? "1 Dienst" : $"{anzahl} Diensten";

    private static IEnumerable<Person> Vergleichsgruppe(PlanungsKontext ctx, Diensttyp typ) =>
        ctx.AktivePersonen.Where(p => p.IstQualifiziert(typ));
}

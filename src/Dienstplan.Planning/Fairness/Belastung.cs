using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Planning.Fairness;

/// <summary>Kennzahlen zur bisherigen Belastung einer Person, berechnet aus dem Planungskontext.</summary>
public static class Belastung
{
    public static int DiensteImMonat(PlanungsKontext ctx, int personId, int jahr, int monat) =>
        ctx.DienstTage(personId).Count(d => d.Year == jahr && d.Month == monat);

    public static int DiensteImMonat(PlanungsKontext ctx, int personId, int jahr, int monat, Diensttyp typ) =>
        ctx.DienstTage(personId).Count(d => d.Year == jahr && d.Month == monat && ctx.PersonAm(d, typ) == personId);

    public static int DiensteImJahr(PlanungsKontext ctx, int personId, int jahr) =>
        ctx.DienstTage(personId).Count(d => d.Year == jahr);

    public static decimal WochenendPunkteImMonat(PlanungsKontext ctx, int personId, int jahr, int monat) =>
        WochenendRegel.Punkte(ctx.DienstTage(personId).Where(d => d.Year == jahr && d.Month == monat));

    public static decimal WochenendPunkteImJahr(PlanungsKontext ctx, int personId, int jahr) =>
        WochenendRegel.Punkte(ctx.DienstTage(personId).Where(d => d.Year == jahr));

    public static int GearbeiteteWochenendenImJahr(PlanungsKontext ctx, int personId, int jahr) =>
        ctx.DienstTage(personId)
            .Where(d => d.Year == jahr)
            .Select(WochenendRegel.WochenendStart)
            .Where(s => s.HasValue)
            .Distinct()
            .Count();

    public static int FeiertagsdiensteImJahr(PlanungsKontext ctx, int personId, int jahr) =>
        ctx.DienstTage(personId).Count(d => d.Year == jahr && ctx.IstFeiertag(d));

    public static decimal Pensumfaktor(int pensumProzent) => Math.Max(pensumProzent, 1) / 100m;
}

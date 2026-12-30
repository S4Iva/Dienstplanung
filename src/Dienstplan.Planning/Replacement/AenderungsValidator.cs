using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Planning.Replacement;

public sealed record ValidierungsErgebnis(IReadOnlyList<RegelVerstoss> Verstoesse)
{
    public IEnumerable<RegelVerstoss> Harte => Verstoesse.Where(v => v.Schwere == RegelSchwere.Hart);
    public IEnumerable<RegelVerstoss> Folgewochenende => Verstoesse.Where(v => v.Schwere == RegelSchwere.Folgewochenende);
    public IEnumerable<RegelVerstoss> Warnungen => Verstoesse.Where(v => v.Schwere == RegelSchwere.Weich);

    public bool IstBlockiert => Harte.Any();
    public bool BenoetigtWochenendAusnahme => Folgewochenende.Any();
    public bool BenoetigtBestaetigung => Warnungen.Any();
    public bool OhneBeanstandung => Verstoesse.Count == 0;

    /// <summary>Darf die Änderung mit den gegebenen Bestätigungen durchgeführt werden?</summary>
    public bool Erlaubt(bool warnungenBestaetigt, bool wochenendAusnahmeBestaetigt) =>
        !IstBlockiert
        && (!BenoetigtBestaetigung || warnungenBestaetigt)
        && (!BenoetigtWochenendAusnahme || wochenendAusnahmeBestaetigt);
}

/// <summary>Vollständige Validierung manueller Dienständerungen (§15).</summary>
public static class AenderungsValidator
{
    /// <param name="neuePersonId">null = Dienst wird OFFEN gesetzt.</param>
    public static ValidierungsErgebnis Validiere(PlanungsKontext ctx, DienstSlot slot, int? neuePersonId)
    {
        var probe = ctx.Klonen();
        probe.Setze(slot, null);
        var partner = probe.PersonAm(slot.Partner) is { } pid ? probe.Person(pid) : null;
        var verstoesse = new List<RegelVerstoss>();

        if (neuePersonId is null)
        {
            if (partner is not null && HarteRegeln.PruefeErfahrung(partner, slot.Partner.Typ, null) is not null)
                verstoesse.Add(new(RegelCode.PartnerOhneUnterstuetzung, RegelSchwere.Weich,
                    $"{partner.Kuerzel} ist im {(slot.Partner.Typ == Diensttyp.Gyn ? "Gyn" : "Geburtshilfe")}-Dienst unerfahren und bleibt ohne erfahrene Unterstützung. Bitte zeitnah erfahrene Besetzung eintragen."));
            return new ValidierungsErgebnis(verstoesse);
        }

        var person = probe.Person(neuePersonId.Value)
            ?? throw new ArgumentException($"Person {neuePersonId} ist unbekannt.", nameof(neuePersonId));

        verstoesse.AddRange(HarteRegeln.PruefePerson(probe, person, slot));
        if (HarteRegeln.PruefeErfahrung(person, slot.Typ, partner) is { } erfahrung)
            verstoesse.Add(erfahrung);
        verstoesse.AddRange(WeicheRegeln.Pruefe(probe, person, slot));
        return new ValidierungsErgebnis(verstoesse);
    }
}

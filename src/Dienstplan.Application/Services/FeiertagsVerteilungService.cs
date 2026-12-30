using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Application.Services;

/// <summary>§28 Feiertagsverteilung zu Jahresbeginn unter Berücksichtigung der letzten Jahre.</summary>
public sealed class FeiertagsVerteilungService(
    IPersonRepository personen,
    IAbsenceRepository abwesenheiten,
    IHolidayRepository feiertage,
    IPlanRepository plaene,
    IFeiertagsZuteilungRepository zuteilungen,
    IZeitgeber uhr)
{
    /// <summary>§31.3: Rückblick auf 2 Jahre (Plandaten werden nur 2 Kalenderjahre aufbewahrt).</summary>
    private const int JahreRueckblick = 2;

    public async Task<List<FeiertagsZuteilungDto>> LadeAsync(int jahr, CancellationToken ct = default)
    {
        var start = new DateOnly(jahr, 1, 1);
        var ende = new DateOnly(jahr, 12, 31);
        var kuerzel = (await personen.GetAllAsync(ct: ct)).ToDictionary(p => p.Id, p => p.Kuerzel);
        var ft = (await feiertage.GetImZeitraumAsync(start, ende, ct)).Where(f => f.Aktiv).OrderBy(f => f.Datum).ToList();
        var z = (await zuteilungen.GetImZeitraumAsync(start, ende, ct)).ToDictionary(x => (x.Datum, x.Diensttyp));
        var dienste = (await plaene.GetDutiesAsync(start, ende, ct)).GroupBy(d => (d.Datum, d.Diensttyp)).ToDictionary(g => g.Key, g => g.First());

        return ft.SelectMany(f => Enum.GetValues<Diensttyp>().Select(t =>
        {
            if (dienste.TryGetValue((f.Datum, t), out var d))
                return new FeiertagsZuteilungDto(f.Datum, f.Bezeichnung, t, d.PersonId is { } p ? kuerzel.GetValueOrDefault(p) : null,
                    z.TryGetValue((f.Datum, t), out var zz) && zz.PersonId != d.PersonId ? $"abweichend von Zuteilung ({kuerzel.GetValueOrDefault(zz.PersonId)})" : null, true);
            return new FeiertagsZuteilungDto(f.Datum, f.Bezeichnung, t,
                z.TryGetValue((f.Datum, t), out var v) ? kuerzel.GetValueOrDefault(v.PersonId) : null,
                z.ContainsKey((f.Datum, t)) ? null : "nicht zugeteilt", false);
        })).ToList();
    }

    /// <summary>
    /// Alle Feiertage des Jahres (eine Tabelle, UI-019): aktive mit Gyn- und Geburtshilfe-Besetzung, inaktive ohne Besetzung.
    /// </summary>
    public async Task<List<FeiertagsUebersichtDto>> UebersichtAsync(int jahr, CancellationToken ct = default)
    {
        var stamm = (await feiertage.GetImZeitraumAsync(new DateOnly(jahr, 1, 1), new DateOnly(jahr, 12, 31), ct)).ToDictionary(f => f.Datum);
        var aktive = (await LadeAsync(jahr, ct))
            .GroupBy(z => (z.Datum, z.Feiertag))
            .Select(g =>
            {
                var gyn = g.FirstOrDefault(z => z.Typ == Diensttyp.Gyn);
                var gh = g.FirstOrDefault(z => z.Typ == Diensttyp.Geburtshilfe);
                var hinweise = g.Where(z => z.Hinweis is not null && z.Person is not null).Select(z => $"{z.TypText}: {z.Hinweis}");
                return new FeiertagsUebersichtDto(g.Key.Datum, g.Key.Feiertag, gyn?.Person, gh?.Person, g.Any(z => z.Geplant),
                    string.Join("; ", hinweise) is { Length: > 0 } h ? h : null, stamm.GetValueOrDefault(g.Key.Datum)?.Id ?? 0);
            });
        var inaktive = stamm.Values.Where(f => !f.Aktiv)
            .Select(f => new FeiertagsUebersichtDto(f.Datum, f.Bezeichnung, null, null, false, null, f.Id, Aktiv: false));
        return aktive.Concat(inaktive).OrderBy(u => u.Datum).ToList();
    }

    /// <summary>
    /// Kandidaten für die manuelle Zuteilung eines Feiertagsdienstes (§28): alle aktiven, qualifizierten Personen
    /// mit Prüfung der harten Regeln und Feiertagsbilanz (laufendes Jahr ohne diesen Feiertag, 2 Vorjahre).
    /// </summary>
    /// <param name="partnerVorgeben">true: Der andere Dienst des Tages wird hypothetisch mit <paramref name="partnerPersonId"/> besetzt (UI-018).</param>
    public async Task<List<FeiertagsKandidatDto>> KandidatenAsync(
        DateOnly datum, Diensttyp typ, bool partnerVorgeben = false, int? partnerPersonId = null, CancellationToken ct = default)
    {
        var slot = new DienstSlot(datum, typ);
        var (ctx, feiertagsTage) = await KontextOhneSlotAsync(datum, typ, ct, partnerVorgeben ? slot.Partner : null);
        if (partnerVorgeben && partnerPersonId is { } vorgabe && !ctx.PersonAm(slot.Partner).HasValue)
            ctx.Setze(slot.Partner, vorgabe);
        var partner = ctx.PersonAm(slot.Partner) is { } pid ? ctx.Person(pid) : null;
        var heute = uhr.Heute;

        var liste = ctx.AktivePersonen.Where(p => p.IstQualifiziert(typ) && !p.IstEhemalig(heute)).Select(p =>
        {
            var verstoesse = HarteRegeln.PruefePerson(ctx, p, slot);
            if (HarteRegeln.PruefeErfahrung(p, typ, partner) is { } e) verstoesse.Add(e);
            var tage = ctx.DienstTage(p.Id).Where(d => d != datum && feiertagsTage.Contains(d)).ToList();
            return new FeiertagsKandidatDto(p.Id, p.Kuerzel, verstoesse.Count == 0, verstoesse.FirstOrDefault()?.Meldung,
                tage.Count(d => d.Year == datum.Year), tage.Count(d => d.Year < datum.Year && d.Year >= datum.Year - JahreRueckblick));
        })
        .OrderByDescending(k => k.Zulaessig).ThenBy(k => k.FeiertageJahr).ThenBy(k => k.FeiertageVorjahre).ThenBy(k => k.Kuerzel)
        .ToList();

        liste.Insert(0, new FeiertagsKandidatDto(null, string.Empty, true, null, 0, 0));
        return liste;
    }

    public async Task<int?> AktuelleZuteilungAsync(DateOnly datum, Diensttyp typ, CancellationToken ct = default) =>
        (await zuteilungen.GetImZeitraumAsync(datum, datum, ct)).FirstOrDefault(z => z.Diensttyp == typ)?.PersonId;

    /// <summary>Manuelle Zuteilung eines Feiertagsdienstes. Harte Regeln blockieren; bereits geplante Tage über die Dienständerung.</summary>
    public async Task<ServiceErgebnis> SetzeAsync(DateOnly datum, Diensttyp typ, int? personId, CancellationToken ct = default)
    {
        if (!(await feiertage.GetImZeitraumAsync(datum, datum, ct)).Any(f => f.Aktiv))
            return ServiceErgebnis.Fehler($"Der {datum:dd.MM.yyyy} ist kein aktiver Feiertag.");
        if ((await plaene.GetDutiesAsync(datum, datum, ct)).Any(d => d.Diensttyp == typ))
            return ServiceErgebnis.Fehler("Dieser Monat ist bereits geplant – bitte den Dienst über die Dienständerung anpassen.");

        if (personId is { } pid)
        {
            var kandidat = (await KandidatenAsync(datum, typ, ct: ct)).FirstOrDefault(k => k.PersonId == pid);
            if (kandidat is null)
                return ServiceErgebnis.Fehler("Die Person ist nicht aktiv oder nicht für diesen Dienst qualifiziert.");
            if (!kandidat.Zulaessig)
                return ServiceErgebnis.Fehler($"Zuteilung nicht möglich: {kandidat.Grund}");
        }

        await zuteilungen.SetzeAsync(datum, typ, personId, uhr.Jetzt, ct);
        return ServiceErgebnis.Ok(personId is null ? "Zuteilung entfernt." : "Feiertagsdienst zugeteilt.");
    }

    /// <summary>Kontext mit Diensten und Zuteilungen rund um das Datum – ohne den zu bearbeitenden Slot (und ggf. ohne die Vorgabe des Partnerslots).</summary>
    private async Task<(PlanungsKontext Ctx, HashSet<DateOnly> FeiertagsTage)> KontextOhneSlotAsync(DateOnly datum, Diensttyp typ, CancellationToken ct, DienstSlot? ohneVorgabe = null)
    {
        var von = new DateOnly(datum.Year - JahreRueckblick, 1, 1);
        var bis = new DateOnly(datum.Year, 12, 31).AddDays(14);
        var alleFeiertage = await feiertage.GetImZeitraumAsync(von, bis, ct);
        var dienste = (await plaene.GetDutiesAsync(von.AddDays(-14), bis, ct)).Select(d => new DienstEintrag(d.Datum, d.Diensttyp, d.PersonId)).ToList();
        var geplant = dienste.Select(d => (d.Datum, d.Typ)).ToHashSet();
        var vorgaben = (await zuteilungen.GetImZeitraumAsync(von, bis, ct))
            .Where(z => !geplant.Contains((z.Datum, z.Diensttyp)) && !(z.Datum == datum && z.Diensttyp == typ)
                && !(ohneVorgabe is { } o && z.Datum == o.Datum && z.Diensttyp == o.Typ))
            .Select(z => new DienstEintrag(z.Datum, z.Diensttyp, z.PersonId));

        var ctx = PlanungsKontext.Erstelle(await personen.GetAllAsync(ct: ct), await abwesenheiten.GetImZeitraumAsync(von, bis, ct),
            alleFeiertage, [.. dienste.Where(d => !(d.Datum == datum && d.Typ == typ)), .. vorgaben]);
        return (ctx, alleFeiertage.Where(f => f.Aktiv).Select(f => f.Datum).ToHashSet());
    }

    /// <summary>
    /// Verteilt alle Feiertagsdienste des Jahres neu. Bereits geplante Feiertage (Monat mit Plan) bleiben unverändert.
    /// </summary>
    public async Task<FeiertagsVerteilungErgebnis> VerteileAsync(int jahr, int? seed = null, CancellationToken ct = default)
    {
        var wirksamerSeed = seed ?? SeededRandomProvider.NeuerSeed();
        var von = new DateOnly(jahr - JahreRueckblick, 1, 1);
        var bis = new DateOnly(jahr, 12, 31).AddDays(14);
        var alleFeiertage = await feiertage.GetImZeitraumAsync(von, bis, ct);
        var jahresFeiertage = alleFeiertage.Where(f => f.Aktiv && f.Datum.Year == jahr).ToList();
        if (jahresFeiertage.Count == 0)
            return new(false, $"Für {jahr} sind keine aktiven Feiertage erfasst.", wirksamerSeed, []);

        var dienste = await plaene.GetDutiesAsync(von.AddDays(-14), bis, ct);
        var historie = dienste.Select(d => new DienstEintrag(d.Datum, d.Diensttyp, d.PersonId)).ToList();

        // Zuteilungen früherer Jahre, deren Feiertag noch nicht geplant wurde, zählen zur Historie.
        var geplant = historie.Select(h => (h.Datum, h.Typ)).ToHashSet();
        historie.AddRange((await zuteilungen.GetImZeitraumAsync(von, new DateOnly(jahr - 1, 12, 31), ct))
            .Where(z => !geplant.Contains((z.Datum, z.Diensttyp)))
            .Select(z => new DienstEintrag(z.Datum, z.Diensttyp, z.PersonId)));

        var vorschlaege = FeiertagsVerteiler.Verteile(new FeiertagsEingabe(
            jahr, wirksamerSeed, await personen.GetAllAsync(ct: ct),
            await abwesenheiten.GetImZeitraumAsync(von, bis, ct), alleFeiertage, historie));

        var neu = vorschlaege.Where(v => v.PersonId.HasValue && v.Grund is null).Select(v => new FeiertagsZuteilung
        {
            Jahr = jahr, Datum = v.Datum, Diensttyp = v.Typ, PersonId = v.PersonId!.Value, Seed = wirksamerSeed, ErstelltAm = uhr.Jetzt,
        }).ToList();
        await zuteilungen.ErsetzeAsync(jahresFeiertage.Select(f => f.Datum).ToList(), neu, ct);

        var offen = vorschlaege.Count(v => v.PersonId is null);
        return new(true, $"{neu.Count} Feiertagsdienste {jahr} zugeteilt (Seed {wirksamerSeed})" + (offen > 0 ? $", {offen} ohne zulässige Person." : "."),
            wirksamerSeed, await LadeAsync(jahr, ct));
    }
}

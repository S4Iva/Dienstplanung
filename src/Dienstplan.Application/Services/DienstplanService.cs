using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Randomization;
using Dienstplan.Planning.Replacement;
using Dienstplan.Planning.Rules;

namespace Dienstplan.Application.Services;

/// <summary>Monatsplanung, manuelle Änderungen, Ausfall/Ersatz und Tausch (§14–§17).</summary>
public sealed class DienstplanService(
    IPlanRepository plaene,
    IPersonRepository personen,
    IHolidayRepository feiertage,
    KontextLader lader,
    SaldoService saldo,
    IFeiertagsZuteilungRepository feiertagsZuteilungen,
    IZeitgeber uhr,
    AktuelleSitzung sitzung,
    MonatsPlaner planer)
{
    private string? AktiverBenutzer => sitzung.AktuellerBenutzer?.Benutzername;
    /// <param name="mitKonflikten">Bestehende Dienste gegen alle harten Regeln prüfen und Konflikte markieren (UI-001).</param>
    public async Task<MonatsplanDto> LadeMonatAsync(int jahr, int monat, bool mitKonflikten = false, CancellationToken ct = default)
    {
        var version = await plaene.GetAktuellePlanVersionAsync(jahr, monat, ct);
        var konflikte = mitKonflikten && version is not null
            ? (await HinweiseAsync(version, ct)).Where(h => h.IstKonflikt).GroupBy(h => h.DutyId).ToDictionary(g => g.Key, g => g.First().Text)
            : [];
        return Abbilde(jahr, monat, version, konflikte, await KuerzelAsync(ct), await AktiveFeiertageAsync(jahr, monat, ct));
    }

    /// <summary>Monatsplan und aktuelle Planungshinweise in einem Durchgang (Monatsplanung, UI-022).</summary>
    public async Task<(MonatsplanDto Plan, IReadOnlyList<PlanungsHinweisDto> Hinweise)> LadeMonatMitHinweisenAsync(int jahr, int monat, CancellationToken ct = default)
    {
        var version = await plaene.GetAktuellePlanVersionAsync(jahr, monat, ct);
        var hinweise = version is null ? [] : await HinweiseAsync(version, ct);
        var konflikte = hinweise.Where(h => h.IstKonflikt).GroupBy(h => h.DutyId).ToDictionary(g => g.Key, g => g.First().Text);
        return (Abbilde(jahr, monat, version, konflikte, await KuerzelAsync(ct), await AktiveFeiertageAsync(jahr, monat, ct)), hinweise);
    }

    private async Task<Dictionary<int, string>> KuerzelAsync(CancellationToken ct) =>
        (await personen.GetAllAsync(ct: ct)).ToDictionary(p => p.Id, p => p.Kuerzel);

    private async Task<Dictionary<DateOnly, Holiday>> AktiveFeiertageAsync(int jahr, int monat, CancellationToken ct)
    {
        var start = new DateOnly(jahr, monat, 1);
        return (await feiertage.GetImZeitraumAsync(start, start.AddMonths(1).AddDays(-1), ct)).Where(f => f.Aktiv).ToDictionary(f => f.Datum);
    }

    private static MonatsplanDto Abbilde(
        int jahr, int monat, PlanVersion? version, IReadOnlyDictionary<int, string> konflikte, IReadOnlyDictionary<int, string> kuerzel, IReadOnlyDictionary<DateOnly, Holiday> feiertagListe)
    {
        var start = new DateOnly(jahr, monat, 1);
        var ende = start.AddMonths(1).AddDays(-1);
        var dienste = version?.Duties ?? [];

        var tage = new List<TagesZeile>();
        for (var d = start; d <= ende; d = d.AddDays(1))
        {
            var tag = d;
            DienstDto? Dto(Diensttyp typ) => dienste.FirstOrDefault(x => x.Datum == tag && x.Diensttyp == typ) is { } x
                ? new DienstDto(x.Id, x.Datum, x.Diensttyp, x.PersonId, x.PersonId is { } pid ? kuerzel.GetValueOrDefault(pid) : null, x.Status, x.ManuellGeaendert, x.OffenGrund,
                    konflikte.GetValueOrDefault(x.Id))
                : null;
            tage.Add(new TagesZeile(d, WochenendRegel.IstWochenende(d), feiertagListe.ContainsKey(d),
                feiertagListe.GetValueOrDefault(d)?.Bezeichnung, WochenendRegel.Punkte(d), Dto(Diensttyp.Gyn), Dto(Diensttyp.Geburtshilfe)));
        }

        return new MonatsplanDto(jahr, monat, version?.Id, version?.Seed, version?.Status, version?.ErstelltAm, tage);
    }

    /// <summary>
    /// Kalenderdaten für <paramref name="anzahlMonate"/> Monate ab Startmonat. Feiertage werden immer angezeigt,
    /// noch nicht geplante Feiertage mit ihrer Vorab-Zuteilung (§28).
    /// </summary>
    public async Task<List<KalenderMonatDto>> KalenderAsync(int jahr, int startMonat, int anzahlMonate, CancellationToken ct = default)
    {
        var start = new DateOnly(jahr, startMonat, 1);
        var ende = start.AddMonths(anzahlMonate).AddDays(-1);
        var kuerzel = (await personen.GetAllAsync(ct: ct)).ToDictionary(p => p.Id, p => p.Kuerzel);
        var vorgaben = (await feiertagsZuteilungen.GetImZeitraumAsync(start, ende, ct)).ToDictionary(z => (z.Datum, z.Diensttyp), z => z.PersonId);

        var monate = new List<KalenderMonatDto>();
        for (var m = start; m <= ende; m = m.AddMonths(1))
        {
            var plan = await LadeMonatAsync(m.Year, m.Month, ct: ct);
            var zellen = new List<KalenderTagDto?>();
            zellen.AddRange(Enumerable.Repeat<KalenderTagDto?>(null, ((int)m.DayOfWeek + 6) % 7));
            foreach (var t in plan.Tage)
            {
                string? Text(DienstDto? d, Diensttyp typ) => d is not null
                    ? d.Kurz
                    : t.IstFeiertag && vorgaben.TryGetValue((t.Datum, typ), out var pid) ? kuerzel.GetValueOrDefault(pid) : null;
                var istVorgabe = !plan.Vorhanden && t.IstFeiertag && (vorgaben.ContainsKey((t.Datum, Diensttyp.Gyn)) || vorgaben.ContainsKey((t.Datum, Diensttyp.Geburtshilfe)));
                zellen.Add(new KalenderTagDto(t.Datum, t.IstWochenende, t.IstFeiertag, t.FeiertagName,
                    Text(t.Gyn, Diensttyp.Gyn), Text(t.Geburtshilfe, Diensttyp.Geburtshilfe),
                    t.Gyn?.IstOffen == true, t.Geburtshilfe?.IstOffen == true, istVorgabe, t.Gyn, t.Geburtshilfe));
            }
            monate.Add(new KalenderMonatDto(m.Year, m.Month, plan.Vorhanden, zellen));
        }
        return monate;
    }

    /// <summary>Kalenderdaten eines einzelnen Tages (z. B. für den Feiertagsdialog).</summary>
    public async Task<KalenderTagDto> KalenderTagAsync(DateOnly datum, CancellationToken ct = default) =>
        (await KalenderAsync(datum.Year, datum.Month, 1, ct))[0].Zellen.OfType<KalenderTagDto>().Single(t => t.Datum == datum);

    /// <summary>
    /// §31.1 Nr. 1: Ein Monat darf nur generiert werden, solange er noch nicht begonnen hat.
    /// Liefert den Grund der Sperre oder null, wenn Generieren erlaubt ist.
    /// </summary>
    public string? GenerierenGesperrtGrund(int jahr, int monat) =>
        uhr.Heute >= new DateOnly(jahr, monat, 1)
            ? $"{Texte.Monat(monat)} {jahr} hat bereits begonnen. Ab dem 1. eines Monats wird nicht mehr neu generiert – "
              + "bitte einzelne Dienste über „Ändern“, „Ausfall melden“ oder einen Tausch anpassen."
            : null;

    /// <summary>
    /// Generiert einen Monatsplan. Ein freigegebener Plan wird nur nach ausdrücklicher Bestätigung ersetzt.
    /// Begonnene Monate (§31.1) und Planungen ohne qualifizierte aktive Personen (UI-002) werden abgelehnt.
    /// </summary>
    public async Task<GenerierungsErgebnis> GeneriereAsync(
        int jahr, int monat, int? seed = null, bool freigegebenenPlanUeberschreiben = false, bool manuelleAenderungenBeibehalten = true,
        CancellationToken ct = default)
    {
        var aktuell = await plaene.GetAktuellePlanVersionAsync(jahr, monat, ct);
        if (GenerierenGesperrtGrund(jahr, monat) is { } gesperrt)
            return new(false, false, gesperrt, [], aktuell?.Id, aktuell?.Seed);
        if (aktuell?.Status == PlanStatus.Freigegeben && !freigegebenenPlanUeberschreiben)
            return new(false, true, $"Der Plan für {Texte.Monat(monat)} {jahr} ist bereits freigegeben. Neu generieren nur nach ausdrücklicher Bestätigung.", [], aktuell.Id, aktuell.Seed);

        var daten = await lader.LadeAsync(jahr, monat, ct);
        if (!HatAktivePersonen(daten.Personen, jahr, monat))
            return new(false, false, $"Bitte zuerst Personen anlegen: Für {Texte.Monat(monat)} {jahr} ist keine aktive Person beschäftigt. Es wurde kein Plan erstellt.",
                [], aktuell?.Id, aktuell?.Seed, PersonenFehlen: true);

        var fixiert = manuelleAenderungenBeibehalten && aktuell is not null
            ? aktuell.Duties.Where(d => d.ManuellGeaendert && d.PersonId.HasValue).Select(Abbildung.AlsEintrag).ToList()
            : [];
        var wirksamerSeed = seed ?? SeededRandomProvider.NeuerSeed();
        var monatsStart = new DateOnly(jahr, monat, 1);
        var monatsEnde = monatsStart.AddMonths(1).AddDays(-1);
        var ausserhalb = daten.Dienste.Where(d => d.Datum < monatsStart || d.Datum > monatsEnde).Select(Abbildung.AlsEintrag).ToList();

        // §28 Feiertagszuteilungen als Vorgaben übernehmen – nur wenn sie (weiterhin) alle harten Regeln erfüllen.
        var pruefKontext = PlanungsKontext.Erstelle(daten.Personen, daten.Abwesenheiten, daten.Feiertage, ausserhalb);
        foreach (var f in fixiert)
            pruefKontext.Setze(new DienstSlot(f.Datum, f.Typ), f.PersonId);
        var vorgaben = (await feiertagsZuteilungen.GetImZeitraumAsync(monatsStart, monatsEnde, ct))
            .Where(z => daten.Feiertage.Any(f => f.Aktiv && f.Datum == z.Datum))
            .Select(z => new DienstEintrag(z.Datum, z.Diensttyp, z.PersonId));
        var (gueltigeVorgaben, vorgabenHinweise) = FeiertagsVerteiler.PruefeVorgaben(pruefKontext, vorgaben);
        var manuell = fixiert.Select(f => (f.Datum, f.Typ)).ToHashSet();

        var ergebnis = planer.Plane(new PlanungsEingabe(
            jahr, monat, wirksamerSeed, daten.Personen, daten.Abwesenheiten, daten.Feiertage,
            ausserhalb, [.. fixiert, .. gueltigeVorgaben], daten.SaldoVortrag));
        var hinweise = vorgabenHinweise.Concat(ergebnis.Hinweise).ToList();

        var neu = new PlanVersion
        {
            Jahr = jahr,
            Monat = monat,
            Seed = wirksamerSeed,
            ErstelltAm = uhr.Jetzt,
            Status = PlanStatus.Entwurf,
            Duties = ergebnis.Dienste.Select(d => new Duty
            {
                Datum = d.Datum,
                Diensttyp = d.Typ,
                PersonId = d.PersonId,
                Status = d.Status,
                ManuellGeaendert = manuell.Contains((d.Datum, d.Typ)),
                OffenGrund = d.OffenGrund,
            }).ToList(),
        };

        var protokoll = new ChangeLog
        {
            Benutzername = AktiverBenutzer,
            Datum = uhr.Jetzt,
            Aktion = AenderungsAktion.Generiert,
            Begruendung = $"Monatsplan {monat:00}/{jahr} generiert ({Texte.Zeitraum(monatsStart, monatsEnde)}, {ergebnis.Dienste.Count} Dienste, Seed {wirksamerSeed})"
                + (aktuell is not null ? $", ersetzt Version {aktuell.Id}" : string.Empty)
                + (aktuell?.Status == PlanStatus.Freigegeben ? " – freigegebener Plan nach Bestätigung überschrieben" : string.Empty),
            Regelwarnungen = Kuerze(string.Join(Environment.NewLine, hinweise)),
        };

        var gespeichert = await plaene.SpeichereNeuePlanVersionAsync(neu, protokoll, ct);
        var offen = ergebnis.OffeneDienste.Count();
        return new(true, false, $"Plan für {Texte.Monat(monat)} {jahr} erstellt. Offene Dienste: {offen}. Feiertagszuteilungen übernommen: {gueltigeVorgaben.Count}.", hinweise, gespeichert.Id, wirksamerSeed);
    }

    /// <summary>UI-002: Gibt es im Monat überhaupt eine aktive, beschäftigte Person?</summary>
    private static bool HatAktivePersonen(IEnumerable<Person> alle, int jahr, int monat)
    {
        var start = new DateOnly(jahr, monat, 1);
        var ende = start.AddMonths(1).AddDays(-1);
        return alle.Any(p => p.Aktiv && (p.Eintrittsdatum is null || p.Eintrittsdatum <= ende) && (p.Austrittsdatum is null || p.Austrittsdatum >= start));
    }

    public async Task<ServiceErgebnis> FreigebenAsync(int jahr, int monat, CancellationToken ct = default)
    {
        var version = await plaene.GetAktuellePlanVersionAsync(jahr, monat, ct);
        if (version is null)
            return ServiceErgebnis.Fehler("Für diesen Monat existiert noch kein Plan.");
        if (version.Status == PlanStatus.Freigegeben)
            return ServiceErgebnis.Ok("Der Plan ist bereits freigegeben.");

        await plaene.SetzeStatusAsync(version.Id, PlanStatus.Freigegeben,
            new ChangeLog { Datum = uhr.Jetzt, Benutzername = AktiverBenutzer, Aktion = AenderungsAktion.Freigegeben, Begruendung = $"Monatsplan {monat:00}/{jahr} freigegeben, Dienstsaldo festgeschrieben" }, ct);
        await saldo.FestschreibenAsync(jahr, monat, ct);
        return ServiceErgebnis.Ok("Plan freigegeben, Dienstsaldo festgeschrieben.");
    }

    /// <param name="ausfall">Prüfung wie beim Ausfall: die bisherige Person gilt am Diensttag als nicht verfügbar.</param>
    public async Task<PruefungsDto> PruefeAenderungAsync(int dutyId, int? neuePersonId, bool ausfall = false, CancellationToken ct = default)
    {
        var (duty, ctx) = await LadeDutyMitKontextAsync(dutyId, ct);
        if (ausfall && duty.PersonId is { } bisher)
            ctx.FuegeAbwesenheitHinzu(new Absence { PersonId = bisher, Von = duty.Datum, Bis = duty.Datum, Typ = AbwesenheitsTyp.Ausfall });
        return AlsDto(AenderungsValidator.Validiere(ctx, Slot(duty), neuePersonId));
    }

    /// <summary>
    /// UI-003: Prüft alle aktiven, qualifizierten Personen für einen Dienst in einem Durchgang.
    /// Sortierung: zulässig ohne Warnung (nach Eignung) → mit Warnungen → Ausnahme Folgewochenende → gesperrt.
    /// </summary>
    /// <param name="ausfall">Die bisherige Person fällt aus und erscheint nicht in der Liste.</param>
    public async Task<IReadOnlyList<PersonPruefungDto>> KandidatenPruefungAsync(int dutyId, bool ausfall, CancellationToken ct = default)
    {
        var (duty, ctx) = await LadeDutyMitKontextAsync(dutyId, ct);
        var slot = Slot(duty);
        var rang = ErsatzFinder.FindeErsatz(ctx, slot, new SeededRandomProvider((duty.PlanVersion?.Seed ?? 0) ^ duty.Id))
            .ToDictionary(v => v.Person.Id, v => v.Rang);
        if (ausfall && duty.PersonId is { } bisher)
            ctx.FuegeAbwesenheitHinzu(new Absence { PersonId = bisher, Von = duty.Datum, Bis = duty.Datum, Typ = AbwesenheitsTyp.Ausfall });

        var heute = uhr.Heute;
        return ctx.Personen
            .Where(p => p.IstQualifiziert(duty.Diensttyp) && !p.IstEhemalig(heute) && p.Id != duty.PersonId)
            .Select(p =>
            {
                var v = AenderungsValidator.Validiere(ctx, slot, p.Id);
                var hart = v.Harte.FirstOrDefault();
                return new PersonPruefungDto(p.Id, p.Kuerzel, p.PensumProzent,
                    hart is null ? null : KandidatenErgebnis.RegelText(hart.Code), hart?.Meldung,
                    v.Warnungen.Count(), v.BenoetigtWochenendAusnahme, rang.GetValueOrDefault(p.Id, int.MaxValue));
            })
            .OrderBy(k => !k.Zulaessig).ThenBy(k => k.FolgewochenendeAusnahme).ThenBy(k => k.Warnungen > 0)
            .ThenBy(k => k.Rang).ThenBy(k => k.Kuerzel, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// UI-001 / §31.1 Nr. 2: Dienste einer Person im Zeitraum, die gegen eine harte Regel verstoßen
    /// (z. B. nach nachträglich erfasster Abwesenheit, Deaktivierung, Austritt oder Qualifikationsentzug).
    /// </summary>
    public async Task<IReadOnlyList<DienstDto>> KonflikteDerPersonAsync(int personId, DateOnly von, DateOnly bis, CancellationToken ct = default)
    {
        var dienste = (await plaene.GetDutiesAsync(von, bis, ct)).Where(d => d.PersonId == personId).ToList();
        if (dienste.Count == 0)
            return [];

        var kuerzel = await KuerzelAsync(ct);
        var ergebnis = new List<DienstDto>();
        foreach (var monat in dienste.GroupBy(d => (d.Datum.Year, d.Datum.Month)))
        {
            var ctx = (await lader.LadeAsync(monat.Key.Year, monat.Key.Month, ct)).Kontext();
            foreach (var d in monat)
            {
                var person = ctx.Person(personId);
                if (person is null) continue;
                var verstoss = HarteVerstoesse(ctx, d).FirstOrDefault();
                if (verstoss is not null)
                    ergebnis.Add(new DienstDto(d.Id, d.Datum, d.Diensttyp, d.PersonId, kuerzel.GetValueOrDefault(personId), d.Status, d.ManuellGeaendert, d.OffenGrund, verstoss.Meldung));
            }
        }
        return ergebnis.OrderBy(d => d.Datum).ThenBy(d => d.Typ).ToList();
    }

    /// <summary>Alle (nicht archivierten) Dienste einer Person im Zeitraum.</summary>
    public async Task<IReadOnlyList<DienstDto>> DiensteDerPersonAsync(int personId, DateOnly von, DateOnly bis, CancellationToken ct = default) =>
        (await plaene.GetDutiesAsync(von, bis, ct)).Where(d => d.PersonId == personId)
            .Select(d => new DienstDto(d.Id, d.Datum, d.Diensttyp, d.PersonId, null, d.Status, d.ManuellGeaendert, d.OffenGrund))
            .ToList();

    /// <summary>Harte Regelverstöße (inkl. Folgewochenende und Erfahrung) eines bestehenden, besetzten Dienstes im Kontext.</summary>
    private static List<RegelVerstoss> HarteVerstoesse(PlanungsKontext ctx, Duty d)
    {
        if (d.PersonId is not { } pid || ctx.Person(pid) is not { } person)
            return [];
        var slot = Slot(d);
        var verstoesse = HarteRegeln.PruefePerson(ctx, person, slot);
        var partner = ctx.PersonAm(slot.Partner) is { } p2 ? ctx.Person(p2) : null;
        if (HarteRegeln.PruefeErfahrung(person, slot.Typ, partner) is { } e)
            verstoesse.Add(e);
        return verstoesse;
    }

    /// <summary>
    /// Manuelle Dienständerung (§15). Harte Verstöße blockieren immer, weiche benötigen Bestätigung,
    /// die Folgewochenendregel eine gesonderte Bestätigung. Alles wird protokolliert.
    /// </summary>
    public Task<AenderungsErgebnis> AendereDienstAsync(
        int dutyId, int? neuePersonId, string? begruendung, bool warnungenBestaetigt, bool wochenendAusnahmeBestaetigt, CancellationToken ct = default) =>
        AendereIntern(dutyId, neuePersonId, begruendung, warnungenBestaetigt, wochenendAusnahmeBestaetigt, AenderungsAktion.ManuellZugewiesen, ausfall: false, ausfallEintragAnlegen: false, ct);

    /// <summary>
    /// §16: Kurzfristiger Ausfall. Die bisherige Person erhält einen Ausfall-Eintrag für den Tag;
    /// der Dienst wird an die Ersatzperson übergeben oder OFFEN gesetzt.
    /// </summary>
    /// <param name="ausfallEintragAnlegen">
    /// false, wenn die Abwesenheit bereits erfasst ist (Ausfall-Dialog nach Speichern einer Abwesenheit, §31.1 Nr. 2).
    /// </param>
    public Task<AenderungsErgebnis> AusfallErsetzenAsync(
        int dutyId, int? ersatzPersonId, string? begruendung, bool warnungenBestaetigt, bool wochenendAusnahmeBestaetigt,
        bool ausfallEintragAnlegen = true, CancellationToken ct = default) =>
        AendereIntern(dutyId, ersatzPersonId, begruendung, warnungenBestaetigt, wochenendAusnahmeBestaetigt,
            ersatzPersonId is null ? AenderungsAktion.Ausfall : AenderungsAktion.Ersetzt, ausfall: true, ausfallEintragAnlegen, ct);

    private async Task<AenderungsErgebnis> AendereIntern(
        int dutyId, int? neuePersonId, string? begruendung, bool warnungenBestaetigt, bool wochenendAusnahmeBestaetigt,
        AenderungsAktion aktion, bool ausfall, bool ausfallEintragAnlegen, CancellationToken ct)
    {
        var (duty, ctx) = await LadeDutyMitKontextAsync(dutyId, ct);
        if (duty.PlanVersion?.Status == PlanStatus.Archiviert)
            return new(false, "Dienste archivierter Planversionen können nicht geändert werden.", [], [], []);

        var alt = duty.PersonId;
        Absence? ausfallEintrag = null;
        if (ausfall && alt is { } altId)
        {
            var eintrag = new Absence { PersonId = altId, Von = duty.Datum, Bis = duty.Datum, Typ = AbwesenheitsTyp.Ausfall, Bemerkung = "Kurzfristiger Ausfall" };
            ctx.FuegeAbwesenheitHinzu(eintrag);
            if (ausfallEintragAnlegen && !ctx.AbwesenheitenAm(altId, duty.Datum).Any(a => a.IstSperrend && a != eintrag))
                ausfallEintrag = eintrag;
        }

        if (neuePersonId == alt && !ausfall)
            return new(false, "Die Person ist bereits eingeteilt.", [], [], []);

        var validierung = AenderungsValidator.Validiere(ctx, Slot(duty), neuePersonId);
        var dto = AlsDto(validierung);
        if (!validierung.Erlaubt(warnungenBestaetigt, wochenendAusnahmeBestaetigt))
        {
            var grund = validierung.IstBlockiert ? "Änderung blockiert: harte Regel verletzt."
                : validierung.BenoetigtWochenendAusnahme && !wochenendAusnahmeBestaetigt ? "Folgewochenendregel: gesonderte Bestätigung der Ausnahme erforderlich."
                : "Regelwarnungen müssen ausdrücklich bestätigt werden.";
            return new(false, grund, dto.Harte, dto.Folgewochenende, dto.Warnungen);
        }

        duty.PersonId = neuePersonId;
        duty.Person = null;
        duty.Status = neuePersonId is null ? DienstStatus.Offen : DienstStatus.Besetzt;
        duty.ManuellGeaendert = true;
        duty.OffenGrund = neuePersonId is null ? (ausfall ? "Ausfall – noch kein Ersatz" : "Manuell freigegeben") + Anhang(begruendung) : null;

        var log = new ChangeLog
        {
            Benutzername = AktiverBenutzer,
            Datum = uhr.Jetzt,
            DutyId = duty.Id,
            AltePersonId = alt,
            NeuePersonId = neuePersonId,
            Aktion = aktion,
            Begruendung = begruendung,
            Regelwarnungen = Verbinde(dto.Folgewochenende.Concat(dto.Warnungen)),
            BestaetigteAusnahmen = Ausnahmen(validierung.BenoetigtBestaetigung, validierung.BenoetigtWochenendAusnahme),
        };

        await plaene.SpeichereAenderungenAsync([duty], [log], ausfallEintrag is null ? null : [ausfallEintrag], ct);
        await SaldoNachfuehrenAsync(ct, duty);
        return new(true, "Änderung gespeichert und protokolliert.", [], dto.Folgewochenende, dto.Warnungen);
    }

    public async Task<IReadOnlyList<ErsatzVorschlagDto>> ErsatzVorschlaegeAsync(int dutyId, CancellationToken ct = default)
    {
        var (duty, ctx) = await LadeDutyMitKontextAsync(dutyId, ct);
        var seed = duty.PlanVersion?.Seed ?? 0;
        return ErsatzFinder.FindeErsatz(ctx, Slot(duty), new SeededRandomProvider(seed ^ duty.Id))
            .Select(v => new ErsatzVorschlagDto(v.Person.Id, v.Person.Kuerzel, v.Rang, v.Ueberbesetzung, v.Warnungen.Select(w => w.Meldung).ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<TauschVorschlagDto>> TauschVorschlaegeAsync(int dutyId, CancellationToken ct = default)
    {
        var (duty, ctx) = await LadeDutyMitKontextAsync(dutyId, ct);
        var monatsDienste = await DiensteDesMonatsAsync(duty.Datum, ct);
        var kuerzel = ctx.Personen.ToDictionary(p => p.Id, p => p.Kuerzel);

        return ErsatzFinder.FindeTausch(ctx, Slot(duty))
            .Select(t => monatsDienste.TryGetValue(t.Gegenstueck, out var gegen)
                ? new TauschVorschlagDto(duty.Id, gegen.Id, gegen.Datum, gegen.Diensttyp,
                    t.PersonZiel is { } a ? kuerzel[a] : null, t.PersonGegenstueck is { } b ? kuerzel[b] : null,
                    t.Warnungen.Select(w => w.Meldung).ToList())
                : null)
            .OfType<TauschVorschlagDto>()
            .ToList();
    }

    /// <summary>
    /// Tauscht die Besetzung zweier Dienste. Wird ausschließlich nach ausdrücklicher Bestätigung ausgeführt (§16).
    /// </summary>
    /// <param name="alsAusfall">Die Person aus Dienst A fällt am Tag von A aus (Ausfall-Eintrag wird angelegt).</param>
    public async Task<AenderungsErgebnis> TauscheAsync(
        int dutyIdA, int dutyIdB, string? begruendung, bool tauschBestaetigt, bool warnungenBestaetigt, bool alsAusfall = false, CancellationToken ct = default)
    {
        if (!tauschBestaetigt)
            return new(false, "Ein Tausch wird erst nach ausdrücklicher Bestätigung durchgeführt.", [], [], []);

        var (a, ctx) = await LadeDutyMitKontextAsync(dutyIdA, ct);
        var b = await plaene.GetDutyAsync(dutyIdB, ct) ?? throw new InvalidOperationException($"Dienst {dutyIdB} nicht gefunden.");
        if (a.PlanVersion?.Status == PlanStatus.Archiviert || b.PlanVersion?.Status == PlanStatus.Archiviert)
            return new(false, "Dienste archivierter Planversionen können nicht getauscht werden.", [], [], []);

        Absence? ausfallEintrag = null;
        if (alsAusfall && a.PersonId is { } ausgefallen)
        {
            ausfallEintrag = new Absence { PersonId = ausgefallen, Von = a.Datum, Bis = a.Datum, Typ = AbwesenheitsTyp.Ausfall, Bemerkung = "Kurzfristiger Ausfall" };
            ctx.FuegeAbwesenheitHinzu(ausfallEintrag);
        }

        var pruefung = ErsatzFinder.PruefeTausch(ctx, Slot(a), Slot(b));
        var harte = pruefung.Verstoesse.Where(v => v.Schwere != RegelSchwere.Weich).Select(v => v.Meldung).ToList();
        var warnungen = pruefung.Warnungen.Select(v => v.Meldung).ToList();
        if (!pruefung.Zulaessig)
            return new(false, "Tausch blockiert: harte Regel verletzt.", harte, [], warnungen);
        if (warnungen.Count > 0 && !warnungenBestaetigt)
            return new(false, "Regelwarnungen müssen ausdrücklich bestätigt werden.", [], [], warnungen);

        var (pa, pb) = (a.PersonId, b.PersonId);
        Setze(a, pb);
        Setze(b, pa);

        var ausnahmen = Ausnahmen(warnungen.Count > 0, false);
        var text = Verbinde(warnungen);
        var aktion = AenderungsAktion.Getauscht;
        var logs = new[]
        {
            new ChangeLog { Datum = uhr.Jetzt, Benutzername = AktiverBenutzer, DutyId = a.Id, AltePersonId = pa, NeuePersonId = pb, Aktion = aktion, Begruendung = TauschText(begruendung, b), Regelwarnungen = text, BestaetigteAusnahmen = ausnahmen },
            new ChangeLog { Datum = uhr.Jetzt, Benutzername = AktiverBenutzer, DutyId = b.Id, AltePersonId = pb, NeuePersonId = pa, Aktion = aktion, Begruendung = TauschText(begruendung, a), Regelwarnungen = text, BestaetigteAusnahmen = ausnahmen },
        };

        await plaene.SpeichereAenderungenAsync([a, b], logs, ausfallEintrag is null ? null : [ausfallEintrag], ct);
        await SaldoNachfuehrenAsync(ct, a, b);
        return new(true, "Tausch durchgeführt und protokolliert.", [], [], warnungen);
    }

    /// <summary>Prüft einen bestehenden Monatsplan erneut gegen alle Regeln (Dashboard-Warnungen, ohne „über Monatsmaximum“).</summary>
    public async Task<IReadOnlyList<string>> PlanungswarnungenAsync(int jahr, int monat, CancellationToken ct = default) =>
        (await PlanungshinweiseAsync(jahr, monat, ct))
            .Where(h => h.Art != HinweisArt.UeberMaximum)
            .Select(h => $"{h.Datum:dd.MM.yyyy} {Texte.Diensttyp(h.Typ)}: {(h.Art == HinweisArt.Offen ? "OFFEN – " : h.IstKonflikt ? "Konflikt – " : string.Empty)}{h.Text}")
            .ToList();

    /// <summary>Aktuelle Hinweise zu allen Diensten eines Monats (Konflikte, OFFEN, übergangene Wünsche, Mehrbedarf).</summary>
    public async Task<IReadOnlyList<PlanungsHinweisDto>> PlanungshinweiseAsync(int jahr, int monat, CancellationToken ct = default)
    {
        var version = await plaene.GetAktuellePlanVersionAsync(jahr, monat, ct);
        return version is null ? [] : await HinweiseAsync(version, ct);
    }

    private async Task<List<PlanungsHinweisDto>> HinweiseAsync(PlanVersion version, CancellationToken ct)
    {
        var ctx = (await lader.LadeAsync(version.Jahr, version.Monat, ct)).Kontext();
        var hinweise = new List<PlanungsHinweisDto>();
        foreach (var d in version.Duties.OrderBy(d => d.Datum).ThenBy(d => d.Diensttyp))
        {
            if (d.PersonId is not { } pid)
            {
                hinweise.Add(new(d.Datum, d.Diensttyp, d.Id, HinweisArt.Offen, null, d.OffenGrund ?? "kein Grund gespeichert"));
                continue;
            }

            var kuerzel = ctx.Person(pid)?.Kuerzel;
            foreach (var v in HarteVerstoesse(ctx, d))
                hinweise.Add(new(d.Datum, d.Diensttyp, d.Id, HinweisArt.Konflikt, kuerzel, v.Meldung));

            foreach (var v in AenderungsValidator.Validiere(ctx, Slot(d), pid).Warnungen)
            {
                HinweisArt? art = v.Code switch
                {
                    RegelCode.FreiWunsch => HinweisArt.FreiWunsch,
                    RegelCode.Wochenendkontingent => HinweisArt.Wochenendkontingent,
                    RegelCode.DreiInFolge => HinweisArt.DreiInFolge,
                    RegelCode.Monatsmaximum => HinweisArt.UeberMaximum,
                    _ => null,
                };
                if (art is { } a)
                    hinweise.Add(new(d.Datum, d.Diensttyp, d.Id, a, kuerzel, v.Meldung));
            }
        }
        return hinweise;
    }

    private async Task<(Duty Duty, PlanungsKontext Ctx)> LadeDutyMitKontextAsync(int dutyId, CancellationToken ct)
    {
        var duty = await plaene.GetDutyAsync(dutyId, ct) ?? throw new InvalidOperationException($"Dienst {dutyId} nicht gefunden.");
        var daten = await lader.LadeAsync(duty.Datum.Year, duty.Datum.Month, ct);
        return (duty, daten.Kontext());
    }

    private async Task<Dictionary<DienstSlot, Duty>> DiensteDesMonatsAsync(DateOnly datum, CancellationToken ct)
    {
        var start = new DateOnly(datum.Year, datum.Month, 1);
        return (await plaene.GetDutiesAsync(start, start.AddMonths(1).AddDays(-1), ct))
            .GroupBy(Slot).ToDictionary(g => g.Key, g => g.First());
    }

    /// <summary>Änderungen in freigegebenen Monaten aktualisieren die festgeschriebenen Saldo-Werte.</summary>
    private async Task SaldoNachfuehrenAsync(CancellationToken ct, params Duty[] dienste)
    {
        foreach (var (j, m) in dienste.Where(d => d.PlanVersion?.Status == PlanStatus.Freigegeben)
                     .Select(d => (d.Datum.Year, d.Datum.Month)).Distinct())
            await saldo.FestschreibenAsync(j, m, ct);
    }

    private static void Setze(Duty d, int? personId)
    {
        d.PersonId = personId;
        d.Person = null;
        d.Status = personId is null ? DienstStatus.Offen : DienstStatus.Besetzt;
        d.OffenGrund = personId is null ? "Durch Tausch frei geworden" : null;
        d.ManuellGeaendert = true;
    }

    private static DienstSlot Slot(Duty d) => new(d.Datum, d.Diensttyp);

    private static PruefungsDto AlsDto(ValidierungsErgebnis v) => new(
        v.Harte.Select(x => x.Meldung).ToList(),
        v.Folgewochenende.Select(x => x.Meldung).ToList(),
        v.Warnungen.Select(x => x.Meldung).ToList());

    private static string? Ausnahmen(bool weich, bool wochenende)
    {
        var teile = new List<string>();
        if (weich) teile.Add("Regelwarnungen ausdrücklich bestätigt");
        if (wochenende) teile.Add("Ausnahme Folgewochenendregel gesondert bestätigt");
        return teile.Count == 0 ? null : string.Join("; ", teile);
    }

    private static string? Verbinde(IEnumerable<string> texte)
    {
        var s = string.Join(Environment.NewLine, texte);
        return s.Length == 0 ? null : Kuerze(s);
    }

    private static string Kuerze(string s) => s.Length <= 4000 ? s : s[..3997] + "...";

    private static string Anhang(string? begruendung) => string.IsNullOrWhiteSpace(begruendung) ? string.Empty : $": {begruendung}";

    private static string TauschText(string? begruendung, Duty partner) =>
        $"Tausch mit {partner.Datum:dd.MM.yyyy} {Texte.Diensttyp(partner.Diensttyp)}" + Anhang(begruendung);
}

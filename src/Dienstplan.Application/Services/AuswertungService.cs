using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;

namespace Dienstplan.Application.Services;

/// <summary>§17 Protokoll, §18 Jahresstatistik, §19 Export und Dashboard-Daten.</summary>
public sealed class AuswertungService(
    IPersonRepository personen,
    IHolidayRepository feiertage,
    IPlanRepository plaene,
    IChangeLogRepository protokoll,
    AbwesenheitService abwesenheiten,
    DienstplanService dienstplan,
    IExcelExportService export,
    SaldoService saldo,
    IFeiertagsZuteilungRepository zuteilungen,
    IZeitgeber uhr)
{
    /// <summary>Anzahl Tage der Dashboard-Vorschau (UI-014).</summary>
    public const int VorschauTage = 14;

    /// <param name="ehemaligeAnzeigen">§31.3: deaktivierte/ausgetretene Personen nur auf Wunsch.</param>
    public async Task<List<PersonJahresStatistik>> JahresstatistikAsync(int jahr, bool ehemaligeAnzeigen = true, CancellationToken ct = default)
    {
        var dienste = await plaene.GetDutiesAsync(new DateOnly(jahr, 1, 1), new DateOnly(jahr, 12, 31), ct);
        var alle = (await personen.GetAllAsync(ct: ct)).Where(p => ehemaligeAnzeigen || !p.IstEhemalig(uhr.Heute));
        return StatistikRechner.Berechne(jahr, alle, dienste.Select(Abbildung.AlsEintrag), await feiertage.GetAllAsync(ct));
    }

    public async Task<List<ChangeLogDto>> ProtokollAsync(CancellationToken ct = default)
    {
        var kuerzel = (await personen.GetAllAsync(ct: ct)).ToDictionary(p => p.Id, p => p.Kuerzel);
        string? K(int? id) => id is { } i ? kuerzel.GetValueOrDefault(i, $"#{i}") : null;
        return (await protokoll.GetAllAsync(ct: ct))
            .OrderByDescending(c => c.Datum).ThenByDescending(c => c.Id)
            .Select(c => new ChangeLogDto(c.Id, c.Datum, c.Duty?.Datum, c.Duty?.Diensttyp, K(c.AltePersonId), K(c.NeuePersonId),
                c.Aktion, c.Begruendung, c.Regelwarnungen, c.BestaetigteAusnahmen, c.Benutzername))
            .ToList();
    }

    public async Task<DashboardDto> DashboardAsync(CancellationToken ct = default)
    {
        var heute = uhr.Heute;
        var (monat, hinweiseMonat) = await dienstplan.LadeMonatMitHinweisenAsync(heute.Year, heute.Month, ct);
        var naechster = heute.AddMonths(1);
        var (folgemonat, hinweiseFolgemonat) = await dienstplan.LadeMonatMitHinweisenAsync(naechster.Year, naechster.Month, ct);

        var alleTage = monat.Tage.Concat(folgemonat.Tage).ToList();
        var naechsteTage = alleTage.Where(t => t.Datum >= heute && t.Datum < heute.AddDays(VorschauTage)).ToList();
        var offene = alleTage
            .SelectMany(t => new[] { t.Gyn, t.Geburtshilfe })
            .OfType<DienstDto>()
            .Where(d => d.IstOffen && d.Datum >= heute)
            .ToList();

        var alle = await personen.GetAllAsync(ct: ct);
        var aktuelle = alle.Where(p => !p.IstEhemalig(heute)).Select(p => p.Id).ToHashSet();
        var statistik = await JahresstatistikAsync(heute.Year, ct: ct);
        var monatsPunkte = monat.Tage
            .SelectMany(t => new[] { t.Gyn, t.Geburtshilfe }).OfType<DienstDto>()
            .Where(d => d.PersonId.HasValue)
            .GroupBy(d => d.PersonId!.Value)
            .ToDictionary(g => g.Key, g => WochenendRegel.Punkte(g.Select(d => d.Datum)));
        var verteilung = statistik.Where(s => aktuelle.Contains(s.PersonId))
            .Select(s => new WochenendVerteilungDto(s.Kuerzel, s.PensumProzent, monatsPunkte.GetValueOrDefault(s.PersonId), s.WochenendPunkte, s.Wochenenden))
            .OrderByDescending(v => v.PunkteJahr)
            .ToList();

        var salden = (await saldo.UebersichtAsync(heute.Year, heute.Month, ehemaligeAnzeigen: false, ct: ct)).Where(z => z.Aktiv && z.Soll > 0).ToList();
        var fairness = salden.Count == 0
            ? new FairnessDto(0, 0, 0, null, null, false)
            : Fairness(salden.MinBy(z => z.RelativerSaldo)!, salden.MaxBy(z => z.RelativerSaldo)!);

        // UI-001/UI-014: Warnungen des laufenden und des Folgemonats (ab heute), ohne reine Mehrbedarfshinweise.
        var warnungen = hinweiseMonat.Concat(hinweiseFolgemonat)
            .Where(h => h.Datum >= heute && h.Art != HinweisArt.UeberMaximum)
            .OrderBy(h => h.Datum).ThenBy(h => h.Typ)
            .Select(h => $"{h.Datum:dd.MM.yyyy} {Texte.Diensttyp(h.Typ)}: {(h.IstKonflikt ? "Konflikt – " : h.Art == HinweisArt.Offen ? "OFFEN – " : string.Empty)}{h.Text}")
            .ToList();

        var naechsteAbwesenheiten = await abwesenheiten.NaechsteAsync(heute, 30, ct);
        var schritte = await ErsteSchritteAsync(alle, folgemonat, heute, ct);

        return new DashboardDto(naechsteTage, folgemonat, offene, naechsteAbwesenheiten, verteilung, warnungen, fairness, schritte);
    }

    /// <summary>UI-002: Checkliste für den Einstieg und den monatlichen Ablauf.</summary>
    private async Task<List<ErsterSchrittDto>> ErsteSchritteAsync(List<Domain.Entities.Person> alle, MonatsplanDto folgemonat, DateOnly heute, CancellationToken ct)
    {
        var aktive = alle.Where(p => !p.IstEhemalig(heute)).ToList();
        var personenOk = aktive.Any(p => p.KannGyn) && aktive.Any(p => p.KannGeburtshilfe);
        var jahr = folgemonat.Jahr;
        var jahresFeiertage = (await feiertage.GetImZeitraumAsync(new DateOnly(jahr, 1, 1), new DateOnly(jahr, 12, 31), ct)).Where(f => f.Aktiv).ToList();
        var feiertageOk = folgemonat.Vorhanden || jahresFeiertage.Count == 0
            || (await zuteilungen.GetImZeitraumAsync(new DateOnly(jahr, 1, 1), new DateOnly(jahr, 12, 31), ct)).Count > 0;
        var abwesenheitenOk = folgemonat.Vorhanden || (await abwesenheiten.AlleAsync(ct: ct)).Count > 0;

        return
        [
            new(1, "Personen anlegen (mindestens je eine Person für Gyn und Geburtshilfe)", "Personenverwaltung", personenOk),
            new(2, "Abwesenheiten und Wünsche erfassen", "Abwesenheiten", abwesenheitenOk),
            new(3, $"Feiertage {jahr} prüfen und verteilen", "Feiertage", feiertageOk),
            new(4, $"{folgemonat.Titel} planen", "Monatsplanung", folgemonat.Vorhanden),
            new(5, $"Plan {folgemonat.Titel} prüfen und freigeben", "Monatsplanung", folgemonat.Status == PlanStatus.Freigegeben),
        ];
    }

    private static FairnessDto Fairness(SaldoZeileDto min, SaldoZeileDto max)
    {
        var spanne = max.RelativerSaldo - min.RelativerSaldo;
        return new FairnessDto(min.RelativerSaldo, max.RelativerSaldo, spanne, min.Kuerzel, max.Kuerzel, spanne > FairnessDto.Schwelle);
    }

    public async Task ExportiereMonatAsync(int jahr, int monat, string pfad, CancellationToken ct = default) =>
        export.ExportiereMonatsplan(await dienstplan.LadeMonatAsync(jahr, monat, ct: ct), pfad);

    public async Task ExportiereJahrAsync(int jahr, string pfad, CancellationToken ct = default)
    {
        var monate = new List<MonatsplanDto>();
        for (var m = 1; m <= 12; m++)
            monate.Add(await dienstplan.LadeMonatAsync(jahr, m, ct: ct));

        var feiertagsDienste = monate.SelectMany(m => m.Tage).Where(t => t.IstFeiertag)
            .Select(t => new FeiertagsDienstDto(t.Datum, t.FeiertagName ?? string.Empty, t.Gyn?.PersonKuerzel, t.Geburtshilfe?.PersonKuerzel, t.IstWochenende))
            .ToList();

        var saldoZeilen = new List<SaldoZeileDto>();
        foreach (var m in monate.Where(m => m.Vorhanden))
            saldoZeilen.AddRange(await saldo.UebersichtAsync(jahr, m.Monat, ct: ct));

        export.ExportiereJahr(jahr, monate, await JahresstatistikAsync(jahr, ct: ct), feiertagsDienste, saldoZeilen, pfad);
    }
}

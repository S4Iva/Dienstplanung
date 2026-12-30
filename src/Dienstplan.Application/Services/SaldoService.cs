using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;

namespace Dienstplan.Application.Services;

/// <summary>
/// §26 Fortlaufender Dienstsaldo. Berücksichtigt werden alle Monate mit (nicht archiviertem) Plan.
/// Freigegebene Monate verwenden festgeschriebene Werte, alle anderen werden live berechnet.
/// Kein Rücksetzen zum Jahreswechsel; neue Personen starten mit 0 (Soll erst ab Eintritt).
/// Nach Ablauf der Aufbewahrungsfrist gelöschte Monate wirken über den festgeschriebenen Saldo-Übertrag weiter (§31.3).
/// </summary>
public sealed class SaldoService(
    IPersonRepository personen,
    IAbsenceRepository abwesenheiten,
    IHolidayRepository feiertage,
    IPlanRepository plaene,
    ISaldoRepository salden,
    IZeitgeber uhr)
{
    private sealed record MonatsWert(
        int PersonId, int Jahr, int Monat, int Pensum, int Tage, int Verfuegbar,
        decimal Gewicht, decimal SummeGewichte, int DiensteGesamt, decimal Soll, int Dienste, bool Festgeschrieben)
    {
        public decimal Saldo => Dienste - Soll;
        public int Schluessel => Jahr * 12 + Monat;
        public decimal Grundsoll => SollRegel.Grundsoll(Pensum, Verfuegbar, Tage);
    }

    private sealed record Grundlage(
        List<Person> Personen, List<Absence> Abwesenheiten, List<Duty> Dienste, List<MonatsWert> Werte, Dictionary<int, SaldoUebertrag> Uebertraege)
    {
        /// <summary>Festgeschriebener Stand gelöschter Monate, sofern er vor dem Zielmonat endet.</summary>
        public SaldoStand Uebertrag(int personId, int zielSchluessel) =>
            Uebertraege.TryGetValue(personId, out var u) && u.BisSchluessel <= zielSchluessel ? new SaldoStand(u.Soll, u.Dienste) : default;
    }

    /// <summary>Kumulierter Saldo je Person bis Ende des Vormonats (Vortrag für die Planung) inkl. Saldo-Übertrag.</summary>
    public async Task<IReadOnlyDictionary<int, SaldoStand>> VortragAsync(int jahr, int monat, CancellationToken ct = default)
    {
        var g = await LadeAsync(jahr, monat, ct);
        var grenze = jahr * 12 + monat;
        var summen = g.Werte.Where(w => w.Schluessel < grenze)
            .GroupBy(w => w.PersonId)
            .ToDictionary(x => x.Key, x => new SaldoStand(x.Sum(w => w.Soll), x.Sum(w => w.Dienste)));
        foreach (var id in g.Uebertraege.Keys)
            summen[id] = summen.GetValueOrDefault(id) + g.Uebertrag(id, grenze);
        return summen;
    }

    /// <param name="ehemaligeAnzeigen">§31.3: deaktivierte/ausgetretene Personen nur auf Wunsch.</param>
    public async Task<List<SaldoZeileDto>> UebersichtAsync(int jahr, int monat, bool ehemaligeAnzeigen = true, CancellationToken ct = default)
    {
        var g = await LadeAsync(jahr, monat, ct);
        var feiertagsDaten = (await feiertage.GetAllAsync(ct)).Where(f => f.Aktiv).Select(f => f.Datum).ToHashSet();
        var ziel = jahr * 12 + monat;
        var jahresStart = jahr * 12 + 1;
        var monatsEnde = new DateOnly(jahr, monat, DateTime.DaysInMonth(jahr, monat));

        var zeilen = new List<SaldoZeileDto>();
        foreach (var p in g.Personen.Where(p => ehemaligeAnzeigen || !p.IstEhemalig(uhr.Heute)).OrderBy(p => p.Kuerzel, StringComparer.CurrentCultureIgnoreCase))
        {
            var eigene = g.Werte.Where(w => w.PersonId == p.Id).ToList();
            var aktuell = eigene.SingleOrDefault(w => w.Schluessel == ziel);
            var basis = g.Uebertrag(p.Id, ziel).Saldo;
            var gesamt = basis + eigene.Where(w => w.Schluessel <= ziel).Sum(w => w.Saldo);
            if (aktuell is null || (!p.Aktiv && aktuell.Dienste == 0 && gesamt == 0))
                continue;

            var jahresDienste = g.Dienste.Where(d => d.PersonId == p.Id && d.Datum.Year == jahr && d.Datum <= monatsEnde).ToList();
            zeilen.Add(new SaldoZeileDto(
                jahr, monat, p.Id, p.Kuerzel, p.Aktiv, aktuell.Pensum, aktuell.Tage, aktuell.Verfuegbar,
                AbwesenheitsText(g.Abwesenheiten.Where(a => a.PersonId == p.Id), jahr, monat),
                aktuell.Grundsoll, aktuell.Gewicht, aktuell.SummeGewichte, aktuell.DiensteGesamt,
                aktuell.Soll, SollRegel.Monatsmaximum(aktuell.Grundsoll), aktuell.Dienste, aktuell.Saldo,
                Uebertrag: basis + eigene.Where(w => w.Schluessel < jahresStart).Sum(w => w.Saldo),
                SaldoVorMonat: basis + eigene.Where(w => w.Schluessel < ziel).Sum(w => w.Saldo),
                Jahressaldo: gesamt,
                RelativerSaldo: SaldoRechner.RelativerSaldoAnzeige(gesamt, aktuell.Pensum),
                WochenendDienste: jahresDienste.Count(d => WochenendRegel.IstWochenende(d.Datum)),
                FeiertagsDienste: jahresDienste.Count(d => feiertagsDaten.Contains(d.Datum)),
                aktuell.Festgeschrieben));
        }
        return zeilen;
    }

    /// <summary>
    /// Schreibt die Monatswerte fest (bei Freigabe bzw. Änderungen in freigegebenen Monaten).
    /// Ein bereits festgeschriebenes Pensum bleibt erhalten, damit spätere Pensumänderungen nicht rückwirken.
    /// </summary>
    public async Task FestschreibenAsync(int jahr, int monat, CancellationToken ct = default)
    {
        var vorhanden = (await salden.GetAllAsync(ct)).Where(s => s.Jahr == jahr && s.Monat == monat).ToDictionary(s => s.PersonId);
        var start = new DateOnly(jahr, monat, 1);
        var ende = start.AddMonths(1).AddDays(-1);
        var alle = await personen.GetAllAsync(ct: ct);
        var abw = await abwesenheiten.GetImZeitraumAsync(start, ende, ct);
        var dienste = await plaene.GetDutiesAsync(start, ende, ct);

        var werte = BerechneMonat(alle, p => vorhanden.GetValueOrDefault(p.Id)?.PensumProzent ?? p.PensumProzent, jahr, monat, abw, dienste)
            .Where(w => w.Soll != 0 || w.Dienste != 0)
            .Select(w => new MonatsSaldo
            {
                PersonId = w.PersonId, Jahr = jahr, Monat = monat, PensumProzent = w.Pensum, TageImMonat = w.Tage,
                VerfuegbareTage = w.Verfuegbar, Gewicht = w.Gewicht, SummeGewichte = w.SummeGewichte,
                DiensteGesamt = w.DiensteGesamt, Soll = w.Soll, Dienste = w.Dienste, FestgeschriebenAm = uhr.Jetzt,
            }).ToList();

        await salden.ErsetzeMonatAsync(jahr, monat, werte, ct);
    }

    private async Task<Grundlage> LadeAsync(int bisJahr, int bisMonat, CancellationToken ct)
    {
        var ziel = bisJahr * 12 + bisMonat;
        var versionen = (await plaene.GetPlanMonateAsync(ct)).Where(v => v.Jahr * 12 + v.Monat <= ziel).ToList();
        var monate = versionen.Select(v => (v.Jahr, v.Monat)).Append((bisJahr, bisMonat)).Distinct().OrderBy(m => m).ToList();
        var freigegeben = versionen.Where(v => v.Status == PlanStatus.Freigegeben).Select(v => (v.Jahr, v.Monat)).ToHashSet();

        var von = new DateOnly(monate[0].Item1, monate[0].Item2, 1);
        var bis = new DateOnly(bisJahr, bisMonat, 1).AddMonths(1).AddDays(-1);
        var alle = await personen.GetAllAsync(ct: ct);
        var abw = await abwesenheiten.GetImZeitraumAsync(von, bis, ct);
        var dienste = await plaene.GetDutiesAsync(von, bis, ct);
        var fest = (await salden.GetAllAsync(ct)).ToLookup(s => (s.Jahr, s.Monat));

        var werte = new List<MonatsWert>();
        foreach (var (j, m) in monate)
        {
            if (freigegeben.Contains((j, m)) && fest[(j, m)].Any())
                werte.AddRange(fest[(j, m)].Select(s => new MonatsWert(
                    s.PersonId, j, m, s.PensumProzent, s.TageImMonat, s.VerfuegbareTage,
                    s.Gewicht, s.SummeGewichte, s.DiensteGesamt, s.Soll, s.Dienste, true)));
            else
                werte.AddRange(BerechneMonat(alle, p => p.PensumProzent, j, m, abw, dienste));
        }

        return new Grundlage(alle, abw, dienste, werte, (await salden.GetUebertraegeAsync(ct)).ToDictionary(u => u.PersonId));
    }

    private static List<MonatsWert> BerechneMonat(
        IReadOnlyList<Person> alle, Func<Person, int> pensum, int jahr, int monat, IEnumerable<Absence> abw, IEnumerable<Duty> dienste)
    {
        var tage = DateTime.DaysInMonth(jahr, monat);
        var gesamt = SollRegel.DiensteImMonat(jahr, monat);
        var sperrend = abw.Where(a => a.IstSperrend).ToLookup(a => a.PersonId);
        var anzahl = dienste.Where(d => d.PersonId.HasValue && d.Datum.Year == jahr && d.Datum.Month == monat)
            .GroupBy(d => d.PersonId!.Value).ToDictionary(g => g.Key, g => g.Count());

        var basis = alle.Select(p =>
        {
            var verfuegbar = SaldoRechner.VerfuegbareTage(p, jahr, monat, d => sperrend[p.Id].Any(a => a.Umfasst(d)));
            var gewicht = p.Aktiv ? SollRegel.Gewicht(pensum(p), verfuegbar) : 0m;
            return (Person: p, Pensum: pensum(p), Verfuegbar: verfuegbar, Gewicht: gewicht);
        }).ToList();
        var summe = basis.Sum(b => b.Gewicht);

        return basis.Select(b => new MonatsWert(
            b.Person.Id, jahr, monat, b.Pensum, tage, b.Verfuegbar, b.Gewicht, summe, gesamt,
            SollRegel.AnteiligesSoll(b.Gewicht, summe, gesamt), anzahl.GetValueOrDefault(b.Person.Id), false)).ToList();
    }

    private static string AbwesenheitsText(IEnumerable<Absence> abw, int jahr, int monat)
    {
        var start = new DateOnly(jahr, monat, 1);
        var ende = start.AddMonths(1).AddDays(-1);
        return string.Join("; ", abw.Where(a => a.Von <= ende && a.Bis >= start).OrderBy(a => a.Von)
            .Select(a => $"{Texte.Abwesenheit(a.Typ)} {a.Von:dd.MM.}" + (a.Bis != a.Von ? $"–{a.Bis:dd.MM.}" : string.Empty)));
    }
}

using ClosedXML.Excel;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Rules;
using Dienstplan.Planning.Fairness;

namespace Dienstplan.Infrastructure.Export;

/// <summary>§19 Excel-Export mit ClosedXML.</summary>
public sealed class ClosedXmlExportService : IExcelExportService
{
    private static readonly XLColor Wochenende = XLColor.FromHtml("#DDEBF7");
    private static readonly XLColor Feiertag = XLColor.FromHtml("#FFF2CC");
    private static readonly XLColor Offen = XLColor.FromHtml("#F8CBAD");
    private static readonly XLColor Kopf = XLColor.FromHtml("#1F4E78");

    public void ExportiereMonatsplan(MonatsplanDto plan, string pfad)
    {
        using var wb = new XLWorkbook();
        SchreibeMonat(wb, plan);
        wb.SaveAs(pfad);
    }

    public void ExportiereJahr(int jahr, IReadOnlyList<MonatsplanDto> monate, IReadOnlyList<PersonJahresStatistik> statistik,
        IReadOnlyList<FeiertagsDienstDto> feiertagsDienste, IReadOnlyList<SaldoZeileDto> saldo, string pfad)
    {
        using var wb = new XLWorkbook();
        SchreibeJahresuebersicht(wb, jahr, monate);
        SchreibePersonenstatistik(wb, jahr, statistik);
        SchreibeWochenendstatistik(wb, jahr, statistik);
        SchreibeFeiertagsstatistik(wb, jahr, statistik, feiertagsDienste);
        SchreibeDienstsaldo(wb, jahr, saldo);
        foreach (var m in monate.Where(m => m.Vorhanden))
            SchreibeMonat(wb, m);
        wb.SaveAs(pfad);
    }

    private static void SchreibeMonat(XLWorkbook wb, MonatsplanDto plan)
    {
        var ws = wb.Worksheets.Add(Blattname(plan.Titel));
        ws.Cell(1, 1).Value = $"Dienstplan {plan.Titel}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = $"Status: {Texte.PlanStatus(plan.Status)}   Offene Dienste: {plan.OffeneDienste}";

        string[] kopf = ["Datum", "Wochentag", "Gyn", "Geburtshilfe", "Wochenendpunkte", "Feiertag", "Hinweis"];
        SchreibeKopf(ws, 4, kopf);

        var zeile = 5;
        foreach (var t in plan.Tage)
        {
            ws.Cell(zeile, 1).Value = t.Datum.ToDateTime(TimeOnly.MinValue);
            ws.Cell(zeile, 1).Style.DateFormat.Format = "dd.MM.yyyy";
            ws.Cell(zeile, 2).Value = t.Wochentag;
            ws.Cell(zeile, 3).Value = Anzeige(t.Gyn);
            ws.Cell(zeile, 4).Value = Anzeige(t.Geburtshilfe);
            if (t.WochenendPunkte > 0) ws.Cell(zeile, 5).Value = t.WochenendPunkte;
            ws.Cell(zeile, 6).Value = t.FeiertagName ?? string.Empty;
            ws.Cell(zeile, 7).Value = string.Join(" | ", new[] { t.Gyn, t.Geburtshilfe }.Where(d => d?.IstOffen == true).Select(d => $"{d!.TypText}: {d.OffenGrund}"));

            var bereich = ws.Range(zeile, 1, zeile, kopf.Length);
            if (t.IstFeiertag) bereich.Style.Fill.BackgroundColor = Feiertag;
            else if (t.IstWochenende) bereich.Style.Fill.BackgroundColor = Wochenende;
            MarkiereOffen(ws.Cell(zeile, 3), t.Gyn);
            MarkiereOffen(ws.Cell(zeile, 4), t.Geburtshilfe);
            zeile++;
        }

        Legende(ws, zeile + 1);
        Abschliessen(ws, 4, zeile - 1, kopf.Length);
    }

    private static void SchreibeJahresuebersicht(XLWorkbook wb, int jahr, IReadOnlyList<MonatsplanDto> monate)
    {
        var ws = wb.Worksheets.Add("Jahresübersicht");
        ws.Cell(1, 1).Value = $"Jahresübersicht {jahr}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        SchreibeKopf(ws, 3, ["Tag", .. Enumerable.Range(1, 12).SelectMany(m => new[] { $"{Texte.Monat(m)} Gyn", $"{Texte.Monat(m)} GH" })]);

        for (var tag = 1; tag <= 31; tag++)
        {
            ws.Cell(3 + tag, 1).Value = tag;
            foreach (var m in monate)
            {
                if (tag > DateTime.DaysInMonth(jahr, m.Monat)) continue;
                var t = m.Tage.FirstOrDefault(x => x.Datum.Day == tag);
                var spalte = 2 + (m.Monat - 1) * 2;
                ws.Cell(3 + tag, spalte).Value = m.Vorhanden ? Anzeige(t?.Gyn) : string.Empty;
                ws.Cell(3 + tag, spalte + 1).Value = m.Vorhanden ? Anzeige(t?.Geburtshilfe) : string.Empty;
                var datum = new DateOnly(jahr, m.Monat, tag);
                var farbe = t?.IstFeiertag == true ? Feiertag : WochenendRegel.IstWochenende(datum) ? Wochenende : null;
                if (farbe is not null) ws.Range(3 + tag, spalte, 3 + tag, spalte + 1).Style.Fill.BackgroundColor = farbe;
                if (m.Vorhanden) { MarkiereOffen(ws.Cell(3 + tag, spalte), t?.Gyn); MarkiereOffen(ws.Cell(3 + tag, spalte + 1), t?.Geburtshilfe); }
            }
        }

        Legende(ws, 37);
        Abschliessen(ws, 3, 34, 25);
    }

    private static void SchreibePersonenstatistik(XLWorkbook wb, int jahr, IReadOnlyList<PersonJahresStatistik> s)
    {
        var ws = wb.Worksheets.Add("Personenstatistik");
        ws.Cell(1, 1).Value = $"Personenstatistik {jahr}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        string[] kopf = ["Kürzel", "Pensum %", "Aktiv", "Gesamt", "Gyn", "Geburtshilfe", .. Enumerable.Range(1, 12).Select(m => Texte.Monat(m)[..3]), "Dienste je 100 % Pensum"];
        SchreibeKopf(ws, 3, kopf);
        var z = 4;
        foreach (var p in s)
        {
            ws.Cell(z, 1).Value = p.Kuerzel;
            ws.Cell(z, 2).Value = p.PensumProzent;
            ws.Cell(z, 3).Value = p.Aktiv ? "ja" : "nein";
            ws.Cell(z, 4).Value = p.Gesamt;
            ws.Cell(z, 5).Value = p.Gyn;
            ws.Cell(z, 6).Value = p.Geburtshilfe;
            for (var m = 0; m < 12; m++) ws.Cell(z, 7 + m).Value = p.ProMonat[m];
            ws.Cell(z, 19).Value = p.VerhaeltnisZumPensum;
            z++;
        }
        Abschliessen(ws, 3, z - 1, kopf.Length);
    }

    private static void SchreibeWochenendstatistik(XLWorkbook wb, int jahr, IReadOnlyList<PersonJahresStatistik> s)
    {
        var ws = wb.Worksheets.Add("Wochenendstatistik");
        ws.Cell(1, 1).Value = $"Wochenendstatistik {jahr}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = $"Punkte: Freitag {WochenendRegel.PunkteFreitag}, Samstag {WochenendRegel.PunkteSamstag}, Sonntag {WochenendRegel.PunkteSonntag}. Kontingent: {WochenendRegel.KontingentPunkte} Punkte pro Monat bei vier Diensten (unabhängig vom Pensum).";
        string[] kopf = ["Kürzel", "Pensum %", "Freitage", "Samstage", "Sonntage", "Berechnung", "Wochenendpunkte", "Gearbeitete Wochenenden"];
        SchreibeKopf(ws, 4, kopf);
        var z = 5;
        foreach (var p in s)
        {
            ws.Cell(z, 1).Value = p.Kuerzel;
            ws.Cell(z, 2).Value = p.PensumProzent;
            ws.Cell(z, 3).Value = p.Freitage;
            ws.Cell(z, 4).Value = p.Samstage;
            ws.Cell(z, 5).Value = p.Sonntage;
            ws.Cell(z, 6).Value = $"{p.Freitage}×0,5 + {p.Samstage}×1 + {p.Sonntage}×0,5";
            ws.Cell(z, 7).FormulaA1 = $"C{z}*0.5+D{z}*1+E{z}*0.5";
            ws.Cell(z, 8).Value = p.Wochenenden;
            z++;
        }
        Abschliessen(ws, 4, z - 1, kopf.Length);
    }

    private static void SchreibeFeiertagsstatistik(XLWorkbook wb, int jahr, IReadOnlyList<PersonJahresStatistik> s, IReadOnlyList<FeiertagsDienstDto> dienste)
    {
        var ws = wb.Worksheets.Add("Feiertagsstatistik");
        ws.Cell(1, 1).Value = $"Feiertagsstatistik {jahr}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        SchreibeKopf(ws, 3, ["Kürzel", "Pensum %", "Feiertagsdienste"]);
        var z = 4;
        foreach (var p in s)
        {
            ws.Cell(z, 1).Value = p.Kuerzel;
            ws.Cell(z, 2).Value = p.PensumProzent;
            ws.Cell(z, 3).Value = p.Feiertage;
            z++;
        }
        var tabEnde = z - 1;

        z += 2;
        var kopfZeile = z;
        SchreibeKopf(ws, z, ["Datum", "Feiertag", "Gyn", "Geburtshilfe", "Wochenende"]);
        foreach (var d in dienste)
        {
            z++;
            ws.Cell(z, 1).Value = d.Datum.ToDateTime(TimeOnly.MinValue);
            ws.Cell(z, 1).Style.DateFormat.Format = "dd.MM.yyyy";
            ws.Cell(z, 2).Value = d.Bezeichnung;
            ws.Cell(z, 3).Value = d.Gyn ?? "OFFEN";
            ws.Cell(z, 4).Value = d.Geburtshilfe ?? "OFFEN";
            ws.Cell(z, 5).Value = d.IstWochenende ? "ja" : "nein";
            ws.Range(z, 1, z, 5).Style.Fill.BackgroundColor = Feiertag;
        }
        Abschliessen(ws, 3, Math.Max(tabEnde, z), 5);
        ws.Range(kopfZeile, 1, Math.Max(kopfZeile, z), 5).Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
    }

    private static void SchreibeDienstsaldo(XLWorkbook wb, int jahr, IReadOnlyList<SaldoZeileDto> zeilen)
    {
        var ws = wb.Worksheets.Add("Dienstsaldo");
        ws.Cell(1, 1).Value = $"Dienstsaldo {jahr}";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = "Soll = Dienste gesamt × Gewicht / Summe Gewichte (Gewicht = Pensum × verfügbare Tage, ohne Rundung). Maximum = abgerundet 4 × Pensum/100 × verfügbare/Tage. Saldo = Dienste − Soll; Übertrag ins Folgejahr ohne Rücksetzung.";
        string[] kopf = ["Monat", "Kürzel", "Pensum %", "Tage", "Verfügbar", "Abwesenheiten", "Gewicht", "Summe Gewichte", "Dienste gesamt",
            "Soll", "Maximum", "Dienste", "Monatssaldo", "Übertrag Vorjahr", "Jahressaldo", "Relativ je 100 %", "WE-Dienste", "Feiertagsdienste", "Festgeschrieben"];
        SchreibeKopf(ws, 4, kopf);
        var z = 5;
        foreach (var s in zeilen.OrderBy(s => s.Monat).ThenBy(s => s.Kuerzel))
        {
            ws.Cell(z, 1).Value = Texte.Monat(s.Monat);
            ws.Cell(z, 2).Value = s.Kuerzel;
            ws.Cell(z, 3).Value = s.PensumProzent;
            ws.Cell(z, 4).Value = s.TageImMonat;
            ws.Cell(z, 5).Value = s.VerfuegbareTage;
            ws.Cell(z, 6).Value = s.Abwesenheiten;
            ws.Cell(z, 7).Value = s.Gewicht;
            ws.Cell(z, 8).Value = s.SummeGewichte;
            ws.Cell(z, 9).Value = s.DiensteGesamt;
            ws.Cell(z, 10).FormulaA1 = $"IF(H{z}=0,0,I{z}*G{z}/H{z})";
            ws.Cell(z, 11).Value = s.Monatsmaximum;
            ws.Cell(z, 12).Value = s.Dienste;
            ws.Cell(z, 13).FormulaA1 = $"L{z}-J{z}";
            ws.Cell(z, 14).Value = s.Uebertrag;
            ws.Cell(z, 15).Value = s.Jahressaldo;
            ws.Cell(z, 16).FormulaA1 = $"O{z}/(C{z}/100)";
            ws.Cell(z, 17).Value = s.WochenendDienste;
            ws.Cell(z, 18).Value = s.FeiertagsDienste;
            ws.Cell(z, 19).Value = s.Festgeschrieben ? "ja" : "nein";
            ws.Cell(z, 10).Style.NumberFormat.Format = "0.0000";
            ws.Range(z, 13, z, 16).Style.NumberFormat.Format = "0.0000";
            if (s.Jahressaldo < 0) ws.Cell(z, 15).Style.Font.SetFontColor(XLColor.DarkRed);
            z++;
        }
        Abschliessen(ws, 4, z - 1, kopf.Length);
    }

    private static string Anzeige(DienstDto? d) => d is null ? string.Empty : d.IstOffen ? "OFFEN" : d.PersonKuerzel + (d.ManuellGeaendert ? " *" : string.Empty);

    private static void MarkiereOffen(IXLCell zelle, DienstDto? d)
    {
        if (d?.IstOffen != true) return;
        zelle.Style.Fill.BackgroundColor = Offen;
        zelle.Style.Font.SetBold().Font.SetFontColor(XLColor.DarkRed);
    }

    private static void SchreibeKopf(IXLWorksheet ws, int zeile, IReadOnlyList<string> spalten)
    {
        for (var i = 0; i < spalten.Count; i++)
            ws.Cell(zeile, i + 1).Value = spalten[i];
        var r = ws.Range(zeile, 1, zeile, spalten.Count);
        r.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        r.Style.Fill.BackgroundColor = Kopf;
    }

    private static void Legende(IXLWorksheet ws, int zeile)
    {
        ws.Cell(zeile, 1).Value = "Legende:";
        ws.Cell(zeile, 1).Style.Font.SetBold();
        ws.Cell(zeile + 1, 1).Value = "Wochenende"; ws.Cell(zeile + 1, 1).Style.Fill.BackgroundColor = Wochenende;
        ws.Cell(zeile + 2, 1).Value = "Feiertag"; ws.Cell(zeile + 2, 1).Style.Fill.BackgroundColor = Feiertag;
        ws.Cell(zeile + 3, 1).Value = "OFFEN"; ws.Cell(zeile + 3, 1).Style.Fill.BackgroundColor = Offen;
        ws.Cell(zeile + 4, 1).Value = "* = manuell geändert";
    }

    private static void Abschliessen(IXLWorksheet ws, int kopfZeile, int letzteZeile, int spalten)
    {
        if (letzteZeile >= kopfZeile)
            ws.Range(kopfZeile, 1, letzteZeile, spalten).Style.Border.SetInsideBorder(XLBorderStyleValues.Hair).Border.SetOutsideBorder(XLBorderStyleValues.Thin);
        ws.SheetView.FreezeRows(kopfZeile);
        ws.Columns().AdjustToContents();
    }

    private static string Blattname(string name) => name.Length > 31 ? name[..31] : name;
}

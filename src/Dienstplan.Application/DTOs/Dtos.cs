using Dienstplan.Domain.Enums;

namespace Dienstplan.Application.DTOs;

public sealed record ServiceErgebnis(bool Erfolg, IReadOnlyList<string> Meldungen)
{
    /// <summary>Bestehende Dienste, die durch die Änderung eine harte Regel verletzen (UI-001, §31.1 Nr. 2).</summary>
    public IReadOnlyList<DienstDto> BetroffeneDienste { get; init; } = [];

    /// <summary>Id eines neu angelegten Datensatzes (z. B. Person), sonst 0.</summary>
    public int Id { get; init; }

    public static ServiceErgebnis Ok(params string[] meldungen) => new(true, meldungen);
    public static ServiceErgebnis Fehler(params string[] meldungen) => new(false, meldungen);
    public static ServiceErgebnis Fehler(IEnumerable<string> meldungen) => new(false, meldungen.ToList());
    public string Text => string.Join(Environment.NewLine, Meldungen);
}

/// <param name="Konflikt">Harte Regelverletzung des bestehenden Dienstes (z. B. nachträglich erfasster Urlaub), sonst null.</param>
public sealed record DienstDto(
    int Id, DateOnly Datum, Diensttyp Typ, int? PersonId, string? PersonKuerzel,
    DienstStatus Status, bool ManuellGeaendert, string? OffenGrund, string? Konflikt = null)
{
    public const string SymbolManuell = "✎";
    public const string SymbolKonflikt = "⚠";

    public bool IstOffen => Status == DienstStatus.Offen;
    public bool HatKonflikt => Konflikt is not null;

    /// <summary>Kürzel bzw. „OFFEN“ ohne Zusatzsymbole.</summary>
    public string Kurz => PersonKuerzel ?? "OFFEN";

    /// <summary>Anzeige mit Textsymbolen, damit Konflikte und manuelle Änderungen nicht nur farblich erkennbar sind (UI-013).</summary>
    public string Anzeige => (HatKonflikt ? SymbolKonflikt + " " : string.Empty) + Kurz + (ManuellGeaendert ? " " + SymbolManuell : string.Empty);

    public string TypText => Texte.Diensttyp(Typ);

    public string? Tooltip
    {
        get
        {
            var teile = new List<string>();
            if (Konflikt is not null) teile.Add("Konflikt: " + Konflikt);
            if (IstOffen && OffenGrund is not null) teile.Add("OFFEN: " + OffenGrund);
            if (ManuellGeaendert) teile.Add($"{SymbolManuell} manuell geändert (Details im Änderungsprotokoll)");
            return teile.Count == 0 ? null : string.Join(Environment.NewLine, teile);
        }
    }

    public override string ToString() => $"{TypText} {Datum:dd.MM.yyyy}: {Anzeige}";
}

public sealed record TagesZeile(
    DateOnly Datum, bool IstWochenende, bool IstFeiertag, string? FeiertagName, decimal WochenendPunkte,
    DienstDto? Gyn, DienstDto? Geburtshilfe)
{
    public const string SymbolFeiertag = "★";

    public string Wochentag => Texte.Wochentag(Datum);

    /// <summary>Einheitliches Tabellenformat „Fr 01.01.2027“, Feiertage zusätzlich mit Symbol.</summary>
    public string DatumText => Texte.Datum(Datum) + (IstFeiertag ? " " + SymbolFeiertag : string.Empty);

    public string WochenendPunkteText => WochenendPunkte > 0 ? WochenendPunkte.ToString("0.0", Texte.Kultur) : string.Empty;
    public bool HatKonflikt => Gyn?.HatKonflikt == true || Geburtshilfe?.HatKonflikt == true;

    public override string ToString() =>
        $"{Texte.Datum(Datum)}{(FeiertagName is null ? string.Empty : $" ({FeiertagName})")}: Gyn {Gyn?.Anzeige ?? "–"}, Geburtshilfe {Geburtshilfe?.Anzeige ?? "–"}";
}

public sealed record MonatsplanDto(
    int Jahr, int Monat, int? PlanVersionId, int? Seed, PlanStatus? Status, DateTime? ErstelltAm,
    IReadOnlyList<TagesZeile> Tage)
{
    public bool Vorhanden => PlanVersionId.HasValue;
    public int OffeneDienste => Tage.Sum(t => (t.Gyn?.IstOffen == true ? 1 : 0) + (t.Geburtshilfe?.IstOffen == true ? 1 : 0));
    public string Titel => $"{Texte.Monat(Monat)} {Jahr}";
    public int AnzahlDienste => Tage.Count * 2;
    public int Konflikte => Tage.Sum(t => (t.Gyn?.HatKonflikt == true ? 1 : 0) + (t.Geburtshilfe?.HatKonflikt == true ? 1 : 0));
    public override string ToString() => Titel;
}

/// <summary>Art eines Planungshinweises (UI-027: gruppiert je Person und Art).</summary>
public enum HinweisArt
{
    Konflikt = 0,
    Offen = 1,
    FreiWunsch = 2,
    DreiInFolge = 3,
    Wochenendkontingent = 4,
    UeberMaximum = 5,
}

/// <summary>Ein Planungshinweis zu einem bestehenden Dienst (aktueller Stand, nicht Generierungs-Snapshot).</summary>
public sealed record PlanungsHinweisDto(DateOnly Datum, Diensttyp Typ, int DutyId, HinweisArt Art, string? Kuerzel, string Text)
{
    public bool IstKonflikt => Art == HinweisArt.Konflikt;
    public override string ToString() => Text;
}

/// <summary>Zusammengefasste Hinweise: höchstens eine Zeile je Person und Hinweisart.</summary>
public sealed record PlanungsHinweisGruppe(HinweisArt Art, string? Kuerzel, string Text, IReadOnlyList<DateOnly> Tage)
{
    public DateOnly ErsterTag => Tage[0];
    public bool IstKonflikt => Art == HinweisArt.Konflikt;
    public override string ToString() => Text;

    public static string ArtText(HinweisArt art) => art switch
    {
        HinweisArt.Konflikt => "Konflikt mit harter Regel",
        HinweisArt.Offen => "OFFEN",
        HinweisArt.FreiWunsch => "Frei-Wunsch übergangen",
        HinweisArt.DreiInFolge => "drei Dienste im 2-Tage-Takt",
        HinweisArt.Wochenendkontingent => "Wochenendkontingent überschritten",
        HinweisArt.UeberMaximum => "über Monatsmaximum eingeplant (Mehrbedarf)",
        _ => art.ToString(),
    };

    public static List<PlanungsHinweisGruppe> Gruppiere(IEnumerable<PlanungsHinweisDto> hinweise) =>
        hinweise
            .GroupBy(h => (h.Art, h.Art == HinweisArt.Offen ? null : h.Kuerzel))
            .OrderBy(g => g.Key.Art).ThenBy(g => g.Key.Item2, StringComparer.CurrentCultureIgnoreCase)
            .Select(g =>
            {
                var tage = g.Select(h => h.Datum).Distinct().OrderBy(d => d).ToList();
                var liste = string.Join(", ", tage.Take(8).Select(d => d.ToString("dd.MM.", Texte.Kultur))) + (tage.Count > 8 ? " …" : string.Empty);
                var text = g.Key.Art switch
                {
                    HinweisArt.Offen => $"{g.Count()} {(g.Count() == 1 ? "Dienst" : "Dienste")} OFFEN: {liste}",
                    HinweisArt.Konflikt => $"{g.Key.Item2}: {ArtText(g.Key.Art)} – " + string.Join(" · ", g.Select(h => h.Text).Distinct().Take(3)),
                    _ => $"{g.Key.Item2}: {ArtText(g.Key.Art)} ({liste})",
                };
                return new PlanungsHinweisGruppe(g.Key.Art, g.Key.Item2, text, tage);
            })
            .ToList();
}

/// <summary>UI-003: Zulässigkeit einer Person für einen bestimmten Dienst, für die Auswahlliste im Dienstdialog.</summary>
public sealed record PersonPruefungDto(int PersonId, string Kuerzel, int PensumProzent, string? Sperrgrund, string? SperrDetail, int Warnungen, bool FolgewochenendeAusnahme, int Rang)
{
    public bool Zulaessig => Sperrgrund is null;

    public string Text => $"{Kuerzel} ({PensumProzent} %)  ·  " + (Sperrgrund is not null
        ? $"gesperrt: {Sperrgrund}"
        : FolgewochenendeAusnahme ? "nur mit Ausnahme Folgewochenende"
        : Warnungen > 0 ? $"zulässig, {Warnungen} {(Warnungen == 1 ? "Warnung" : "Warnungen")}"
        : "zulässig");

    public override string ToString() => Text;
}

/// <param name="PersonenFehlen">Generieren abgelehnt, weil qualifizierte aktive Personen fehlen (UI-002).</param>
public sealed record GenerierungsErgebnis(
    bool Durchgefuehrt, bool BestaetigungErforderlich, string Meldung, IReadOnlyList<string> Hinweise, int? PlanVersionId, int? Seed, bool PersonenFehlen = false);

public sealed record AenderungsErgebnis(bool Durchgefuehrt, string Meldung, IReadOnlyList<string> Harte, IReadOnlyList<string> Folgewochenende, IReadOnlyList<string> Warnungen);

public sealed record PruefungsDto(IReadOnlyList<string> Harte, IReadOnlyList<string> Folgewochenende, IReadOnlyList<string> Warnungen)
{
    public bool IstBlockiert => Harte.Count > 0;
    public bool BenoetigtWochenendAusnahme => Folgewochenende.Count > 0;
    public bool BenoetigtBestaetigung => Warnungen.Count > 0;
}

public sealed record ErsatzVorschlagDto(int PersonId, string Kuerzel, int Rang, bool Ueberbesetzung, IReadOnlyList<string> Warnungen)
{
    public string WarnungenText => Warnungen.Count == 0 ? "–" : string.Join("; ", Warnungen);
    public string BelastungText => Ueberbesetzung ? "über Monatsmaximum" : "–";
    public override string ToString() => $"Rang {Rang}: {Kuerzel}";
}

public sealed record TauschVorschlagDto(int ZielDutyId, int GegenDutyId, DateOnly GegenDatum, Diensttyp GegenTyp, string? PersonZiel, string? PersonGegen, IReadOnlyList<string> Warnungen)
{
    public string Beschreibung => $"{PersonZiel ?? "–"} übernimmt {GegenDatum:dd.MM.yyyy} ({Texte.Diensttyp(GegenTyp)}), {PersonGegen ?? "–"} übernimmt den ausgefallenen Dienst";
    public string WarnungenText => Warnungen.Count == 0 ? "–" : string.Join("; ", Warnungen);
    public override string ToString() => Beschreibung;
}

public sealed record ChangeLogDto(
    int Id, DateTime Datum, DateOnly? DienstDatum, Diensttyp? DienstTyp, string? AltePerson, string? NeuePerson,
    AenderungsAktion Aktion, string? Begruendung, string? Regelwarnungen, string? BestaetigteAusnahmen, string? Benutzername)
{
    public string AktionText => Texte.Aktion(Aktion);
    public string DienstText => DienstDatum is { } d ? $"{Texte.Datum(d)} {Texte.Diensttyp(DienstTyp ?? Diensttyp.Gyn)}" : "–";

    /// <summary>Betroffener Monat (MM/JJJJ): aus dem Dienst oder – bei Planaktionen – aus der Begründung.</summary>
    public string MonatText => DienstDatum is { } d
        ? d.ToString("MM/yyyy", Texte.Kultur)
        : Begruendung is not null && System.Text.RegularExpressions.Regex.Match(Begruendung, @"Monatsplan (\d{2}/\d{4})") is { Success: true } m ? m.Groups[1].Value : "–";

    public string Suchtext => $"{AktionText} {DienstText} {MonatText} {AltePerson} {NeuePerson} {Begruendung} {Regelwarnungen} {BestaetigteAusnahmen} {Benutzername}";
    public override string ToString() => $"{Datum:dd.MM.yyyy HH:mm} {AktionText} {DienstText}";
}

public sealed record FeiertagsDienstDto(DateOnly Datum, string Bezeichnung, string? Gyn, string? Geburtshilfe, bool IstWochenende);

public sealed record WochenendVerteilungDto(string Kuerzel, int PensumProzent, decimal PunkteMonat, decimal PunkteJahr, int WochenendenJahr)
{
    public override string ToString() => $"{Kuerzel}: {PunkteJahr:0.0} Wochenendpunkte im Jahr";
}

public sealed record AbwesenheitDto(int Id, int PersonId, string Kuerzel, DateOnly Von, DateOnly Bis, AbwesenheitsTyp Typ, string? Bemerkung, bool PersonEhemalig = false)
{
    public string TypText => Texte.Abwesenheit(Typ);
    public bool IstSperrend => Domain.Entities.Absence.IstSperrenderTyp(Typ);
    public bool IstWunsch => Typ is AbwesenheitsTyp.FreiWunsch or AbwesenheitsTyp.Dienstwunsch;
    public string PersonText => PersonEhemalig ? $"{Kuerzel} (ehemalig)" : Kuerzel;

    /// <summary>Eintägig „16.01.2027“, sonst „16.01.–18.01.2027“ (UI-031).</summary>
    public string Zeitraum => Texte.Zeitraum(Von, Bis);

    public override string ToString() => $"{PersonText} {TypText} {Zeitraum}";
}

/// <summary>UI-002: Checkliste „Erste Schritte“ (Navigationsziele als Seitentitel).</summary>
public sealed record ErsterSchrittDto(int Nummer, string Text, string Ziel, bool Erledigt)
{
    public string Anzeige => $"{(Erledigt ? "✔" : "○")} {Nummer}. {Text}";
    public override string ToString() => Anzeige;
}

/// <param name="NaechsteTage">Die nächsten 14 Tage ab heute, monatsübergreifend (UI-014).</param>
/// <param name="Folgemonat">Status des nächsten zu planenden Monats.</param>
public sealed record DashboardDto(
    IReadOnlyList<TagesZeile> NaechsteTage,
    MonatsplanDto Folgemonat,
    IReadOnlyList<DienstDto> OffeneDienste,
    IReadOnlyList<AbwesenheitDto> NaechsteAbwesenheiten,
    IReadOnlyList<WochenendVerteilungDto> Wochenendverteilung,
    IReadOnlyList<string> Warnungen,
    FairnessDto Fairness,
    IReadOnlyList<ErsterSchrittDto> ErsteSchritte)
{
    public bool ErsteSchritteAnzeigen => ErsteSchritte.Any(s => !s.Erledigt);
    public string FolgemonatText => $"Nächster Monat: {Folgemonat.Titel} – " + (Folgemonat.Vorhanden
        ? $"{Texte.PlanStatus(Folgemonat.Status)}, {Folgemonat.OffeneDienste} offene Dienste" + (Folgemonat.Konflikte > 0 ? $", {Folgemonat.Konflikte} Konflikte" : string.Empty)
        : "noch nicht geplant");
}

/// <summary>§26.6 Fairness-Kennzahl: Streuung der relativen Salden (Vollzeit-Dienste) aktiver Personen.</summary>
public sealed record FairnessDto(decimal Minimum, decimal Maximum, decimal Spannweite, string? MinKuerzel, string? MaxKuerzel, bool Auffaellig)
{
    /// <summary>Unverändert 1,5 Vollzeit-Dienste (§31.1 Nr. 3).</summary>
    public const decimal Schwelle = 1.5m;

    public string Text => MinKuerzel is null
        ? "Noch keine Daten."
        : $"Größter Unterschied: {MaxKuerzel} hat {Richtung(Maximum)}, {MinKuerzel} {Richtung(Minimum)} – umgerechnet auf eine Vollzeitstelle. "
          + (Auffaellig
              ? $"Der Abstand von {Spannweite.ToString("0.0", Texte.Kultur)} Diensten liegt über der Schwelle von {Schwelle.ToString("0.0", Texte.Kultur)}; die Planung gleicht das in den nächsten Monaten automatisch aus."
              : "Die Verteilung ist ausgeglichen.");

    public string Erklaerung =>
        "Verglichen wird, wie weit jede Person über oder unter ihrem fairen Anteil an allen Diensten liegt, umgerechnet auf 100 % Pensum. "
        + "Bei Teilzeit schwankt dieser Wert stärker: Ein einzelner Dienst mehr zählt bei 50 % Pensum wie zwei Dienste bei Vollzeit.";

    private static string Richtung(decimal wert) => wert switch
    {
        > 0 => $"{wert.ToString("0.0", Texte.Kultur)} Dienste mehr",
        < 0 => $"{(-wert).ToString("0.0", Texte.Kultur)} Dienste weniger",
        _ => "genau seinen Anteil",
    } + (wert == 0 ? string.Empty : " als der faire Anteil");
}

/// <summary>§26.9 Transparenz: alle Saldo-Werte einer Person für einen Monat.</summary>
public sealed record SaldoZeileDto(
    int Jahr, int Monat, int PersonId, string Kuerzel, bool Aktiv, int PensumProzent,
    int TageImMonat, int VerfuegbareTage, string Abwesenheiten,
    decimal Grundsoll, decimal Gewicht, decimal SummeGewichte, int DiensteGesamt,
    decimal Soll, int Monatsmaximum, int Dienste, decimal Monatssaldo,
    decimal Uebertrag, decimal SaldoVorMonat, decimal Jahressaldo, decimal RelativerSaldo,
    int WochenendDienste, int FeiertagsDienste, bool Festgeschrieben)
{
    /// <summary>Ab dieser Abweichung (Vollzeit-Dienste) gilt eine Person als im Rückstand bzw. Vorsprung.</summary>
    public const decimal AusgeglichenBis = 0.5m;

    public string Berechnung => VerfuegbareTage == 0
        ? "Keine verfügbaren Tage in diesem Monat → fairer Anteil 0, Maximum 0."
        : $"Fairer Anteil = {DiensteGesamt} Dienste × Anteil von {Kuerzel} ({Gewicht.ToString("0.##", Texte.Kultur)} von {SummeGewichte.ToString("0.##", Texte.Kultur)}) = {Soll.ToString("0.00", Texte.Kultur)}. "
          + $"Belastungsgrenze (Maximum) = abgerundet 4 × {PensumProzent} % × {VerfuegbareTage}/{TageImMonat} verfügbare Tage = {Monatsmaximum}. "
          + (Soll > Monatsmaximum ? "Der faire Anteil liegt über dem Maximum, weil es mehr Dienste als Kapazität gibt; der Mehrbedarf wird gleichmäßig verteilt." : string.Empty);

    /// <summary>Bewertung in Worten (UI-004).</summary>
    public string Bewertung => RelativerSaldo < -AusgeglichenBis ? "im Rückstand – wird bevorzugt eingeplant"
        : RelativerSaldo > AusgeglichenBis ? "im Vorsprung – wird seltener eingeplant"
        : "ausgeglichen";

    public string SaldoText => (Jahressaldo > 0 ? "▲ +" : Jahressaldo < 0 ? "▼ " : "● ") + Jahressaldo.ToString("0.0", Texte.Kultur);

    public override string ToString() => $"{Kuerzel}: Saldo {Jahressaldo.ToString("0.0", Texte.Kultur)}, {Bewertung}";
}

public sealed record FeiertagsZuteilungDto(DateOnly Datum, string Feiertag, Diensttyp Typ, string? Person, string? Hinweis, bool Geplant)
{
    public string TypText => Texte.Diensttyp(Typ);
    public string Wochentag => Texte.Wochentag(Datum);
    public string Anzeige => Person ?? (Geplant ? "OFFEN" : "– nicht zugeteilt");
    public override string ToString() => $"{Texte.Datum(Datum)} {Feiertag} {TypText}: {Anzeige}";
}

public sealed record FeiertagsVerteilungErgebnis(bool Durchgefuehrt, string Meldung, int Seed, IReadOnlyList<FeiertagsZuteilungDto> Zuteilungen);

public enum KalenderAnsicht
{
    Monat = 1,
    Quartal = 3,
    Halbjahr = 6,
    Jahr = 12,
}

public sealed record KalenderTagDto(
    DateOnly Datum, bool IstWochenende, bool IstFeiertag, string? FeiertagName,
    string? Gyn, string? Geburtshilfe, bool GynOffen, bool GeburtshilfeOffen, bool IstVorgabe,
    DienstDto? GynDienst = null, DienstDto? GeburtshilfeDienst = null)
{
    public const string SymbolVorgabe = "(V)";

    public bool IstGeplant => GynDienst is not null || GeburtshilfeDienst is not null;
    public int Tag => Datum.Day;
    public string Kurz => Texte.Kultur.DateTimeFormat.GetShortestDayName(Datum.DayOfWeek);
    public bool HatOffene => GynOffen || GeburtshilfeOffen;
    public bool HatKonflikt => GynDienst?.HatKonflikt == true || GeburtshilfeDienst?.HatKonflikt == true;

    /// <summary>Zelltext mit Textkennzeichnung der Vorgabe (UI-013), damit sie nicht nur kursiv erkennbar ist.</summary>
    public string? GynText => Gyn is null ? null : IstVorgabe ? $"{Gyn} {SymbolVorgabe}" : Gyn;
    public string? GeburtshilfeText => Geburtshilfe is null ? null : IstVorgabe ? $"{Geburtshilfe} {SymbolVorgabe}" : Geburtshilfe;

    /// <summary>Kompakter Status für die Jahresansicht (UI-020): ! = offen, ✓ = besetzt, sonst leer.</summary>
    public string StatusSymbol => HatOffene ? "!" : IstGeplant ? "✓" : IstVorgabe ? SymbolVorgabe : string.Empty;

    public string Tooltip => $"{Texte.Wochentag(Datum)}, {Datum:dd.MM.yyyy}"
        + (FeiertagName is null ? string.Empty : $" – {FeiertagName}")
        + $"\nGyn: {Gyn ?? "–"}\nGeburtshilfe: {Geburtshilfe ?? "–"}"
        + (IstVorgabe ? $"\n{SymbolVorgabe} = Feiertagszuteilung, noch nicht geplant" : string.Empty)
        + "\nKlicken zum Bearbeiten";

    public override string ToString() => Tooltip.Replace("\nKlicken zum Bearbeiten", string.Empty).Replace('\n', ' ');
}

/// <summary>Monat im Kalender. <see cref="Zellen"/> enthält führende Leerzellen (null) für den Wochenbeginn Montag.</summary>
public sealed record KalenderMonatDto(int Jahr, int Monat, bool Geplant, IReadOnlyList<KalenderTagDto?> Zellen)
{
    public string Titel => $"{Texte.Monat(Monat)} {Jahr}";
    public int TageMitOffenen => Zellen.Count(z => z?.HatOffene == true);
    public override string ToString() => Titel;
}

/// <summary>Person für die manuelle Feiertagszuteilung inkl. Regelprüfung und Feiertagsbilanz.</summary>
/// <param name="FeiertageJahr">Feiertagsdienste im laufenden Jahr, ohne den bearbeiteten Feiertag (UI-018).</param>
public sealed record FeiertagsKandidatDto(int? PersonId, string Kuerzel, bool Zulaessig, string? Grund, int FeiertageJahr, int FeiertageVorjahre)
{
    public string Text => PersonId is null
        ? "– nicht zugeteilt –"
        : $"{Kuerzel}  ·  {FeiertageJahr} weitere FT dieses Jahr, {FeiertageVorjahre} FT in den 2 Vorjahren" + (Zulaessig ? string.Empty : $"  ·  gesperrt: {Grund}");

    public override string ToString() => Text;
}

public enum FeiertagsStatus
{
    Offen = 0,
    Teilweise = 1,
    Zugeteilt = 2,
    Geplant = 3,
}

/// <summary>Eine Zeile je Feiertag mit Besetzung beider Dienste (Zuteilung oder geplanter Dienst).</summary>
/// <param name="HolidayId">Stammdaten-Id (Bearbeiten/Löschen in derselben Tabelle, UI-019).</param>
public sealed record FeiertagsUebersichtDto(DateOnly Datum, string Feiertag, string? Gyn, string? Geburtshilfe, bool Geplant, string? Hinweis, int HolidayId = 0, bool Aktiv = true)
{
    public string Wochentag => Texte.Wochentag(Datum);
    public string DatumText => Texte.Datum(Datum);

    /// <summary>„OFFEN“ nur für geplante, unbesetzte Dienste; sonst „nicht zugeteilt“ (UI-019).</summary>
    public string GynAnzeige => Anzeige(Gyn);
    public string GeburtshilfeAnzeige => Anzeige(Geburtshilfe);
    public int Besetzt => (Gyn is null ? 0 : 1) + (Geburtshilfe is null ? 0 : 1);

    public FeiertagsStatus Status => Besetzt switch
    {
        0 => FeiertagsStatus.Offen,
        1 => FeiertagsStatus.Teilweise,
        _ => Geplant ? FeiertagsStatus.Geplant : FeiertagsStatus.Zugeteilt,
    };

    public string StatusText => !Aktiv ? "inaktiv (wird nicht geplant)" : (Status, Geplant) switch
    {
        (FeiertagsStatus.Offen, true) => "geplant, beide OFFEN",
        (FeiertagsStatus.Teilweise, true) => "geplant, ein Dienst OFFEN",
        (FeiertagsStatus.Offen, false) => "nicht zugeteilt",
        (FeiertagsStatus.Teilweise, false) => "teilweise zugeteilt",
        (FeiertagsStatus.Zugeteilt, _) => "zugeteilt",
        _ => "geplant",
    };

    private string Anzeige(string? person) => !Aktiv ? "–" : person ?? (Geplant ? "OFFEN" : "– nicht zugeteilt");

    public override string ToString() => $"{DatumText} {Feiertag}: Gyn {GynAnzeige}, Geburtshilfe {GeburtshilfeAnzeige}, {StatusText}";
}

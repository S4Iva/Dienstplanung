using Dienstplan.Domain.Enums;
using Dienstplan.Domain.Rules;

namespace Dienstplan.Domain.Entities;

public class Person
{
    public const int MaxLaengeName = 100;
    public const int MaxLaengeBemerkung = 200;
    public const int MaxPensumProzent = 125;

    /// <summary>§31.3: Kürzel-Präfix anonymisierter ehemaliger Personen.</summary>
    public const string AnonymPraefix = "Ehemalig-";

    public int Id { get; set; }
    public string Kuerzel { get; set; } = string.Empty;

    /// <summary>Optional, nur für die Dienstplanung (§31.2). Keine Gesundheits- oder Privatdaten.</summary>
    public string? Name { get; set; }

    /// <summary>Optional, nur für die Dienstplanung (§31.2). Keine Gesundheits- oder Privatdaten.</summary>
    public string? Bemerkung { get; set; }

    public int PensumProzent { get; set; } = 100;
    public bool KannGyn { get; set; }
    public bool KannGeburtshilfe { get; set; }

    /// <summary>§31.2: Erfahren in Gyn (ersetzt die Dienstjahre).</summary>
    public bool ErfahrenGyn { get; set; }

    /// <summary>§31.2: Erfahren in Geburtshilfe (ersetzt die Dienstjahre).</summary>
    public bool ErfahrenGeburtshilfe { get; set; }

    public bool Aktiv { get; set; } = true;

    /// <summary>Wochentagsverfügbarkeit: true = kann an diesem Tag eingeplant werden.</summary>
    public bool KannMontags { get; set; } = true;
    public bool KannDienstags { get; set; } = true;
    public bool KannMittwochs { get; set; } = true;
    public bool KannDonnerstags { get; set; } = true;
    public bool KannFreitags { get; set; } = true;
    public bool KannSamstags { get; set; } = true;
    public bool KannSonntags { get; set; } = true;

    /// <summary>§31.3: Zeitpunkt der Deaktivierung; Grundlage der Löschfrist (1 Jahr).</summary>
    public DateOnly? DeaktiviertAm { get; set; }

    /// <summary>Beginn der Beschäftigung; null = schon immer beschäftigt. Soll entsteht erst ab diesem Tag.</summary>
    public DateOnly? Eintrittsdatum { get; set; }

    /// <summary>Ende der Beschäftigung (letzter Arbeitstag); null = unbefristet.</summary>
    public DateOnly? Austrittsdatum { get; set; }

    public bool IstBeschaeftigtAm(DateOnly datum) =>
        (Eintrittsdatum is null || datum >= Eintrittsdatum) && (Austrittsdatum is null || datum <= Austrittsdatum);

    public bool KannAn(DateOnly datum) => datum.DayOfWeek switch
    {
        DayOfWeek.Monday => KannMontags,
        DayOfWeek.Tuesday => KannDienstags,
        DayOfWeek.Wednesday => KannMittwochs,
        DayOfWeek.Thursday => KannDonnerstags,
        DayOfWeek.Friday => KannFreitags,
        DayOfWeek.Saturday => KannSamstags,
        DayOfWeek.Sunday => KannSonntags,
        _ => false,
    };

    /// <summary>§31.3: Deaktiviert oder bereits ausgetreten – wird in Listen und Auswahlfeldern ausgeblendet.</summary>
    public bool IstEhemalig(DateOnly heute) => !Aktiv || Austrittsdatum < heute;

    public bool IstAnonymisiert => Kuerzel.StartsWith(AnonymPraefix, StringComparison.Ordinal);

    /// <summary>§31.3: Ab diesem Tag wird die Person gelöscht bzw. anonymisiert (1 Jahr nach Deaktivierung bzw. Austritt).</summary>
    public DateOnly? LoeschbarAb
    {
        get
        {
            var deaktiviert = Aktiv ? null : DeaktiviertAm;
            DateOnly? ende = deaktiviert is { } d && Austrittsdatum is { } a ? (d < a ? d : a) : deaktiviert ?? Austrittsdatum;
            return ende?.AddYears(1);
        }
    }

    public bool IstQualifiziert(Diensttyp typ) => typ switch
    {
        Diensttyp.Gyn => KannGyn,
        Diensttyp.Geburtshilfe => KannGeburtshilfe,
        _ => false,
    };

    public bool IstErfahren(Diensttyp typ) => typ == Diensttyp.Gyn ? ErfahrenGyn : ErfahrenGeburtshilfe;

    /// <summary>Grundmaximum ohne Abwesenheiten. Das wirksame Maximum berücksichtigt verfügbare Tage (siehe <see cref="SollRegel"/>).</summary>
    public int Monatsmaximum => MonatsmaximumRegel.Berechne(PensumProzent);

    public IReadOnlyList<string> Validiere()
    {
        var fehler = new List<string>();
        if (string.IsNullOrWhiteSpace(Kuerzel))
            fehler.Add("Das Kürzel darf nicht leer sein.");
        if (!KannGyn && !KannGeburtshilfe)
            fehler.Add("Mindestens eine Qualifikation (Gyn oder Geburtshilfe) muss vorhanden sein.");
        if (PensumProzent is < 1 or > MaxPensumProzent)
            fehler.Add($"Das Pensum muss zwischen 1 und {MaxPensumProzent} Prozent liegen.");
        if (!KannMontags && !KannDienstags && !KannMittwochs && !KannDonnerstags && !KannFreitags && !KannSamstags && !KannSonntags)
            fehler.Add("Mindestens ein Wochentag muss für Einsätze ausgewählt sein.");
        if (Name is { Length: > MaxLaengeName })
            fehler.Add($"Der Name darf höchstens {MaxLaengeName} Zeichen lang sein.");
        if (Bemerkung is { Length: > MaxLaengeBemerkung })
            fehler.Add($"Die Bemerkung darf höchstens {MaxLaengeBemerkung} Zeichen lang sein.");
        if (Eintrittsdatum is { } ein && Austrittsdatum is { } aus && aus < ein)
            fehler.Add("Das Austrittsdatum darf nicht vor dem Eintrittsdatum liegen.");
        return fehler;
    }

    public override string ToString() => Kuerzel;
}

namespace Dienstplan.Planning.Rules;

public enum RegelCode
{
    Inaktiv,
    Beschaeftigung,
    Wochentag,
    Qualifikation,
    Urlaub,
    Ausfall,
    Abwesenheit,
    DoppelterDienstAmTag,
    Ruhetag,
    Erfahrung,
    Folgewochenende,
    Monatsmaximum,
    DreiInFolge,
    FreiWunsch,
    Wochenendkontingent,
    Wochenendfairness,
    Feiertagsfairness,
    PartnerOhneUnterstuetzung,
}

public enum RegelSchwere
{
    /// <summary>Blockiert immer (§12 harte Regeln, §15).</summary>
    Hart,

    /// <summary>Verbindlich; manuelle Ausnahme nur mit gesonderter Bestätigung und Protokoll (§10.3).</summary>
    Folgewochenende,

    /// <summary>Warnung; nach ausdrücklicher Bestätigung zulässig.</summary>
    Weich,
}

public sealed record RegelVerstoss(RegelCode Code, RegelSchwere Schwere, string Meldung)
{
    public override string ToString() => Meldung;
}

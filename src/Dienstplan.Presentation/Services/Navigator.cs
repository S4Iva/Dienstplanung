using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Services;

/// <summary>Seitenwechsel aus ViewModels heraus (z. B. „Erste Schritte“, „Zur Monatsplanung“), ohne zyklische Abhängigkeiten.</summary>
public sealed class Navigator
{
    /// <summary>Seitentyp und optionale Vorbereitung (z. B. Monat setzen) vor dem Laden.</summary>
    public event Action<Type, Action<SeitenViewModel>?>? Angefordert;

    /// <summary>Daten wurden ersetzt (Wiederherstellung): alle Seiten verwerfen ihren Stand.</summary>
    public event Action<string>? DatenErsetzt;

    /// <summary>Benutzer hat Abmeldung angefordert; die WPF-App kann das Login-Fenster neu öffnen/beenden.</summary>
    public event Action? AbmeldenAngefordert;

    public void Zu<T>(Action<T>? vorbereiten = null) where T : SeitenViewModel =>
        Angefordert?.Invoke(typeof(T), vorbereiten is null ? null : s => vorbereiten((T)s));

    public void Zu(Type seitenTyp) => Angefordert?.Invoke(seitenTyp, null);

    public void MeldeDatenErsetzt(string meldung) => DatenErsetzt?.Invoke(meldung);

    public void Abmelden() => AbmeldenAngefordert?.Invoke();
}

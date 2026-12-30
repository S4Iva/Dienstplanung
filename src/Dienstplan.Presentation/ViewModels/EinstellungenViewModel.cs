using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.Interfaces;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Entities;
using Dienstplan.Domain.Enums;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

/// <summary>Eintrag der Sicherungsliste (UI-017).</summary>
public sealed record SicherungEintrag(string Pfad, DateTime Zeitpunkt, string Art, long Bytes)
{
    public string Datei => System.IO.Path.GetFileName(Pfad);
    public string Groesse => Bytes >= 1024 * 1024 ? $"{Bytes / 1024d / 1024d:0.0} MB" : $"{Math.Max(1, Bytes / 1024)} KB";
    public override string ToString() => $"{Zeitpunkt:dd.MM.yyyy HH:mm} – {Art}";

    public static SicherungEintrag Aus(string pfad)
    {
        var name = System.IO.Path.GetFileName(pfad);
        var art = name.StartsWith("vor_wiederherstellung_", StringComparison.Ordinal) ? "vor Wiederherstellung"
            : name.StartsWith("manuell_", StringComparison.Ordinal) ? "manuell"
            : name.StartsWith("dienstplan_", StringComparison.Ordinal) ? "automatisch (Programmstart)"
            : "sonstige";
        var info = new FileInfo(pfad);
        return new SicherungEintrag(pfad, info.Exists ? info.LastWriteTime : DateTime.MinValue, art, info.Exists ? info.Length : 0);
    }
}

public sealed record RollenAuswahl(BenutzerRolle Rolle, string Name)
{
    public override string ToString() => Name;
}

public partial class EinstellungenViewModel(
    IBackupService backup, Navigator navigator, BenutzerService benutzerService, AktuelleSitzung sitzung, IDialogService dialog) : SeitenViewModel(dialog)
{
    public override string Titel => "Einstellungen";
    public override string Symbol => "\uE713";

    public string DatenbankPfad => backup.DatenbankPfad;
    public string SicherungsVerzeichnis => backup.SicherungsVerzeichnis;
    public string FehlerprotokollPfad => FehlerProtokoll.Pfad;
    public string Version => (Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()).GetName().Version?.ToString(3) ?? "–";

    public ObservableCollection<SicherungEintrag> Sicherungen { get; } = [];
    public ObservableCollection<Benutzer> Benutzer { get; } = [];
    public static IReadOnlyList<RollenAuswahl> Rollen { get; } =
        [new(BenutzerRolle.Planer, "Dienstplan-Bearbeiter"), new(BenutzerRolle.Admin, "Administrator")];

    public bool IstAdmin => sitzung.IstAdmin;
    public string AngemeldetAls => sitzung.AktuellerBenutzer?.Benutzername ?? "nicht angemeldet";

    [ObservableProperty] private Benutzer? _ausgewaehlterBenutzer;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(BenutzerFormularTitel))] private int _benutzerId;
    [ObservableProperty] private string _benutzername = string.Empty;
    [ObservableProperty] private BenutzerRolle _benutzerRolle = BenutzerRolle.Planer;
    [ObservableProperty] private bool _benutzerAktiv = true;
    [ObservableProperty] private string? _benutzerPasswort;
    [ObservableProperty] private string? _benutzerPasswortWiederholt;
    [ObservableProperty] private string? _eigenesPasswort;
    [ObservableProperty] private string? _eigenesPasswortWiederholt;

    public string BenutzerFormularTitel => BenutzerId == 0 ? "Neuen Benutzer anlegen" : $"Benutzer bearbeiten: {Benutzername}";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(WiederherstellenCommand))]
    private SicherungEintrag? _ausgewaehlteSicherung;

    partial void OnAusgewaehlterBenutzerChanged(Benutzer? value)
    {
        if (value is null) return;
        BenutzerId = value.Id;
        Benutzername = value.Benutzername;
        BenutzerRolle = value.Rolle;
        BenutzerAktiv = value.Aktiv;
        BenutzerPasswort = BenutzerPasswortWiederholt = null;
        OnPropertyChanged(nameof(BenutzerFormularTitel));
    }

    protected override async Task LadenInternAsync()
    {
        Sammlung.Fuelle(Sicherungen, backup.VorhandeneSicherungen().Select(SicherungEintrag.Aus));
        if (IstAdmin)
            Sammlung.Fuelle(Benutzer, await benutzerService.AlleAsync());
    }

    [RelayCommand]
    private void NeuerBenutzer()
    {
        AusgewaehlterBenutzer = null;
        BenutzerId = 0;
        Benutzername = string.Empty;
        BenutzerRolle = BenutzerRolle.Planer;
        BenutzerAktiv = true;
        BenutzerPasswort = BenutzerPasswortWiederholt = null;
    }

    [RelayCommand]
    private Task BenutzerSpeichern() => AusfuehrenAsync(async () =>
    {
        if (!IstAdmin)
        {
            Melde("Nur Administratoren dürfen Benutzer verwalten.", MeldungsArt.Fehler);
            return;
        }
        if (BenutzerPasswort != BenutzerPasswortWiederholt)
        {
            Melde("Die beiden neuen Passwörter stimmen nicht überein.", MeldungsArt.Fehler);
            return;
        }
        var benutzer = new Benutzer
        {
            Id = BenutzerId,
            Benutzername = Benutzername,
            Rolle = BenutzerRolle,
            Aktiv = BenutzerAktiv,
        };
        var r = await benutzerService.SpeichernAsync(benutzer, BenutzerPasswort);
        if (!r.Erfolg)
        {
            Melde(r.Text, MeldungsArt.Fehler);
            Dialog.Fehler(r.Text, "Benutzer prüfen");
            return;
        }
        await LadenInternAsync();
        NeuerBenutzer();
        Melde(r.Text);
    }, "Benutzer wird gespeichert …");

    [RelayCommand]
    private Task BenutzerLoeschen() => AusfuehrenAsync(async () =>
    {
        if (!IstAdmin || BenutzerId == 0)
            return;
        if (!Dialog.Bestaetigen($"Benutzer „{Benutzername}“ wirklich löschen?", "Benutzer löschen"))
            return;
        var r = await benutzerService.LoeschenAsync(BenutzerId);
        if (!r.Erfolg)
        {
            Melde(r.Text, MeldungsArt.Fehler);
            Dialog.Fehler(r.Text, "Benutzer nicht gelöscht");
            return;
        }
        await LadenInternAsync();
        NeuerBenutzer();
        Melde(r.Text);
    });

    [RelayCommand]
    private Task EigenesPasswortAendern() => AusfuehrenAsync(async () =>
    {
        var benutzerId = sitzung.AktuellerBenutzer?.Id;
        if (benutzerId is null)
            return;
        var r = await benutzerService.PasswortAendernAsync(benutzerId.Value, EigenesPasswort ?? string.Empty, EigenesPasswortWiederholt);
        if (!r.Erfolg)
        {
            Melde(r.Text, MeldungsArt.Fehler);
            Dialog.Fehler(r.Text, "Passwort prüfen");
            return;
        }
        EigenesPasswort = EigenesPasswortWiederholt = null;
        Melde(r.Text);
    }, "Passwort wird geändert …");

    [RelayCommand]
    private void Abmelden()
    {
        if (!Dialog.Bestaetigen("Die Anwendung abmelden und das Login-Fenster öffnen?", "Abmelden"))
            return;
        sitzung.Abmelden();
        navigator.Abmelden();
    }

    [RelayCommand]
    private Task Sichern() => AusfuehrenAsync(async () =>
    {
        var pfad = await backup.SichernAsync(Path.Combine(SicherungsVerzeichnis, $"manuell_{DateTime.Now:yyyyMMdd_HHmmss}.db"));
        await LadenInternAsync();
        Melde($"Sicherung erstellt: {Path.GetFileName(pfad)}");
    }, "Sicherung läuft …");

    [RelayCommand]
    private Task SichernUnter() => AusfuehrenAsync(async () =>
    {
        var ziel = Dialog.SpeichernUnter("SQLite-Datenbank (*.db)|*.db", $"dienstplan_{DateTime.Now:yyyyMMdd_HHmm}.db");
        if (ziel is null) return;
        Melde($"Sicherung erstellt: {await backup.SichernAsync(ziel)}");
    }, "Sicherung läuft …");

    private bool KannWiederherstellen() => AusgewaehlteSicherung is not null;

    /// <summary>UI-017: Wiederherstellen direkt aus der Liste.</summary>
    [RelayCommand(CanExecute = nameof(KannWiederherstellen))]
    private Task Wiederherstellen() => WiederherstellenAusAsync(AusgewaehlteSicherung?.Pfad);

    [RelayCommand]
    private Task WiederherstellenDatei() => WiederherstellenAusAsync(Dialog.Oeffnen("SQLite-Datenbank (*.db)|*.db", SicherungsVerzeichnis));

    private Task WiederherstellenAusAsync(string? quelle) => AusfuehrenAsync(async () =>
    {
        if (quelle is null) return;
        var beschreibung = SicherungEintrag.Aus(quelle);
        if (!Dialog.Bestaetigen($"Datenbestand vom {beschreibung.Zeitpunkt:dd.MM.yyyy HH:mm} ({beschreibung.Art}) wiederherstellen?\n\n{beschreibung.Datei}\n\n"
                + "Der aktuelle Stand wird vorher automatisch gesichert und anschließend überschrieben.", "Wiederherstellung"))
            return;
        await backup.WiederherstellenAsync(quelle);
        await LadenInternAsync();
        navigator.MeldeDatenErsetzt($"Daten vom {beschreibung.Zeitpunkt:dd.MM.yyyy HH:mm} wurden wiederhergestellt. Alle Seiten zeigen den wiederhergestellten Stand.");
    }, "Wiederherstellung läuft …");
}

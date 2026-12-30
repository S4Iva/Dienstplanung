using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.Domain.Enums;
using Dienstplan.WPF.Services;

namespace Dienstplan.WPF.ViewModels;

/// <summary>
/// Klick auf einen Kalendertag (UI-005): geplante Tage → Dienst ändern / Ausfall melden;
/// ungeplante Feiertage → Feiertagszuteilung (§28, UI-018); ungeplante normale Tage → Sprung zur Monatsplanung.
/// </summary>
public partial class TagDialogViewModel(
    FeiertagsVerteilungService verteilung, DienstplanService dienstplan, IDialogService dialog, KalenderTagDto tag) : ObservableObject
{
    public event EventHandler<bool>? SchliessenAngefordert;

    public KalenderTagDto Tag { get; } = tag;
    public string Titel => Tag.IstFeiertag
        ? $"{Tag.FeiertagName} – {Texte.Wochentag(Tag.Datum)}, {Tag.Datum:dd.MM.yyyy}"
        : $"{Texte.Wochentag(Tag.Datum)}, {Tag.Datum:dd.MM.yyyy}";

    public bool IstGeplant => Tag.IstGeplant;
    public bool IstZuteilung => !Tag.IstGeplant && Tag.IstFeiertag;
    public bool IstUngeplant => !Tag.IstGeplant && !Tag.IstFeiertag;
    public string MonatsText => $"{Texte.Monat(Tag.Datum.Month)} {Tag.Datum.Year}";

    public string GynText => Tag.GynDienst?.Anzeige ?? "–";
    public string GeburtshilfeText => Tag.GeburtshilfeDienst?.Anzeige ?? "–";

    public string? Ergebnis { get; private set; }

    /// <summary>Der Dialog wurde mit „Zur Monatsplanung“ geschlossen.</summary>
    public bool ZurMonatsplanung { get; private set; }

    public ObservableCollection<FeiertagsKandidatDto> GynKandidaten { get; } = [];
    public ObservableCollection<FeiertagsKandidatDto> GeburtshilfeKandidaten { get; } = [];

    [ObservableProperty] private FeiertagsKandidatDto? _gynAuswahl;
    [ObservableProperty] private FeiertagsKandidatDto? _geburtshilfeAuswahl;
    [ObservableProperty] private string? _meldung;

    private int? _gynVorher;
    private int? _ghVorher;
    private bool _laedt;

    public async Task LadenAsync()
    {
        try
        {
            if (!IstZuteilung) return;
            _gynVorher = await verteilung.AktuelleZuteilungAsync(Tag.Datum, Diensttyp.Gyn);
            _ghVorher = await verteilung.AktuelleZuteilungAsync(Tag.Datum, Diensttyp.Geburtshilfe);
            _laedt = true;
            try
            {
                Sammlung.Fuelle(GynKandidaten, await verteilung.KandidatenAsync(Tag.Datum, Diensttyp.Gyn, partnerVorgeben: true, partnerPersonId: _ghVorher));
                Sammlung.Fuelle(GeburtshilfeKandidaten, await verteilung.KandidatenAsync(Tag.Datum, Diensttyp.Geburtshilfe, partnerVorgeben: true, partnerPersonId: _gynVorher));
                GynAuswahl = GynKandidaten.FirstOrDefault(k => k.PersonId == _gynVorher) ?? GynKandidaten[0];
                GeburtshilfeAuswahl = GeburtshilfeKandidaten.FirstOrDefault(k => k.PersonId == _ghVorher) ?? GeburtshilfeKandidaten[0];
            }
            finally
            {
                _laedt = false;
            }
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }

    // UI-018: Die Auswahl im einen Dienst wirkt sofort auf Sperren und Zahlen im anderen.
    partial void OnGynAuswahlChanged(FeiertagsKandidatDto? value)
    {
        if (!_laedt) _ = AndereListeAktualisierenAsync(Diensttyp.Geburtshilfe, value?.PersonId);
    }

    partial void OnGeburtshilfeAuswahlChanged(FeiertagsKandidatDto? value)
    {
        if (!_laedt) _ = AndereListeAktualisierenAsync(Diensttyp.Gyn, value?.PersonId);
    }

    private async Task AndereListeAktualisierenAsync(Diensttyp typ, int? partner)
    {
        try
        {
            var liste = await verteilung.KandidatenAsync(Tag.Datum, typ, partnerVorgeben: true, partnerPersonId: partner);
            _laedt = true;
            try
            {
                var ziel = typ == Diensttyp.Gyn ? GynKandidaten : GeburtshilfeKandidaten;
                var gewaehlt = (typ == Diensttyp.Gyn ? GynAuswahl : GeburtshilfeAuswahl)?.PersonId;
                Sammlung.Fuelle(ziel, liste);
                var neu = ziel.FirstOrDefault(k => k.PersonId == gewaehlt) ?? ziel[0];
                if (typ == Diensttyp.Gyn) GynAuswahl = neu; else GeburtshilfeAuswahl = neu;
            }
            finally
            {
                _laedt = false;
            }
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }

    [RelayCommand]
    private async Task Speichern()
    {
        if (!IstZuteilung) { SchliessenAngefordert?.Invoke(this, false); return; }
        if (GynAuswahl?.PersonId is { } g && g == GeburtshilfeAuswahl?.PersonId)
        {
            Meldung = "Eine Person kann nicht beide Dienste am selben Tag übernehmen.";
            return;
        }

        try
        {
            // Erst entfernen/ändern, was sich ändert – damit sich die beiden Dienste nicht gegenseitig blockieren.
            var aenderungen = new List<(Diensttyp Typ, int? Neu)>();
            if (GynAuswahl?.PersonId != _gynVorher) aenderungen.Add((Diensttyp.Gyn, GynAuswahl?.PersonId));
            if (GeburtshilfeAuswahl?.PersonId != _ghVorher) aenderungen.Add((Diensttyp.Geburtshilfe, GeburtshilfeAuswahl?.PersonId));
            foreach (var (typ, _) in aenderungen)
                await verteilung.SetzeAsync(Tag.Datum, typ, null);

            var fehler = new List<string>();
            foreach (var (typ, neu) in aenderungen.Where(a => a.Neu.HasValue))
            {
                var r = await verteilung.SetzeAsync(Tag.Datum, typ, neu);
                if (r.Erfolg) continue;
                fehler.Add($"{Texte.Diensttyp(typ)}: {r.Text}");
                // Vorherigen Stand wiederherstellen, damit keine Zuteilung verloren geht.
                var vorher = typ == Diensttyp.Gyn ? _gynVorher : _ghVorher;
                if (vorher.HasValue) await verteilung.SetzeAsync(Tag.Datum, typ, vorher);
            }

            if (fehler.Count > 0)
            {
                Meldung = string.Join(Environment.NewLine, fehler);
                await LadenAsync();
                return;
            }

            Ergebnis = aenderungen.Count == 0 ? "Keine Änderung." : "Feiertagszuteilung gespeichert.";
            SchliessenAngefordert?.Invoke(this, true);
        }
        catch (Exception ex)
        {
            FehlerProtokoll.Schreibe(ex);
            Meldung = ex.Message;
        }
    }

    [RelayCommand]
    private void GynDienstAendern() => DienstBearbeiten(Tag.GynDienst, ausfall: false);

    [RelayCommand]
    private void GeburtshilfeDienstAendern() => DienstBearbeiten(Tag.GeburtshilfeDienst, ausfall: false);

    [RelayCommand]
    private void GynAusfall() => DienstBearbeiten(Tag.GynDienst, ausfall: true);

    [RelayCommand]
    private void GeburtshilfeAusfall() => DienstBearbeiten(Tag.GeburtshilfeDienst, ausfall: true);

    public bool GynAusfallMoeglich => Tag.GynDienst?.PersonId is not null;
    public bool GeburtshilfeAusfallMoeglich => Tag.GeburtshilfeDienst?.PersonId is not null;

    private void DienstBearbeiten(DienstDto? dienst, bool ausfall)
    {
        if (dienst is null || (ausfall && dienst.PersonId is null)) return;
        var vm = new DienstDialogViewModel(dienstplan, dialog, dienst, ausfall);
        if (dialog.ZeigeDienstDialog(vm))
        {
            Ergebnis = vm.Ergebnis;
            SchliessenAngefordert?.Invoke(this, true);
        }
    }

    [RelayCommand]
    private void MonatsplanungOeffnen()
    {
        ZurMonatsplanung = true;
        SchliessenAngefordert?.Invoke(this, true);
    }
}

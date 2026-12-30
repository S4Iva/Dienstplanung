using Dienstplan.Application.DTOs;
using Dienstplan.Application.Services;
using Dienstplan.WPF.ViewModels;

namespace Dienstplan.WPF.Services;

/// <summary>
/// §31.1 Nr. 2 / UI-001: Öffnet für jeden betroffenen Dienst nacheinander den Ausfall-Dialog (Ersatz- und Tauschvorschläge).
/// Abgebrochene Fälle bleiben als Planungswarnung sichtbar.
/// </summary>
public static class KonfliktAbarbeitung
{
    public static string Abarbeiten(DienstplanService dienstplan, IDialogService dialog, IReadOnlyList<DienstDto> betroffen, string anlass)
    {
        if (betroffen.Count == 0)
            return string.Empty;

        var liste = string.Join("\n", betroffen.Select(d => $"• {Texte.Datum(d.Datum)} {d.TypText}: {d.PersonKuerzel} – {d.Konflikt}"));
        dialog.Info($"{anlass}\n\nDie Person ist bereits eingeplant:\n{liste}\n\nFür jeden Dienst öffnet sich jetzt nacheinander der Ausfall-Dialog mit Ersatz- und Tauschvorschlägen. "
            + "Wenn Sie einen Dialog abbrechen, bleibt der Dienst als Konflikt markiert (Monatsplanung und Dashboard).",
            "Bereits eingeplante Dienste");

        var erledigt = 0;
        for (var i = 0; i < betroffen.Count; i++)
        {
            var vm = new DienstDialogViewModel(dienstplan, dialog, betroffen[i], istAusfall: true)
            {
                AusfallEintragAnlegen = false,
                Kontext = $"Dienst {i + 1} von {betroffen.Count}: {betroffen[i].Konflikt}",
            };
            if (dialog.ZeigeDienstDialog(vm))
                erledigt++;
        }

        var offen = betroffen.Count - erledigt;
        return offen == 0
            ? (betroffen.Count == 1 ? "Der betroffene Dienst wurde neu besetzt." : $"Alle {betroffen.Count} betroffenen Dienste wurden neu besetzt.")
            : $"{Texte.Anzahl(offen, "Dienst bleibt", "Dienste bleiben")} als Konflikt markiert – bitte in der Monatsplanung bearbeiten.";
    }
}

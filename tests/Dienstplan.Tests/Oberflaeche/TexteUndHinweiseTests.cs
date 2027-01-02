using Dienstplan.Application.DTOs;
using Dienstplan.Domain.Enums;
using Dienstplan.Planning.Planner;
using Dienstplan.Planning.Rules;
using static Dienstplan.Tests.Hilfen.TestDaten;

namespace Dienstplan.Tests.Oberflaeche;

/// <summary>UI-027, UI-031: verständliche, korrekt formulierte Texte.</summary>
public class TexteUndHinweiseTests
{
    [Fact]
    public void UI031_MonatsmaximumMitEinemDienstInEinzahl()
    {
        var p = P(1, pensum: 10);
        // Der freie Zusatzdienst des Quartals ist im Januar bereits genutzt.
        var ctx = PlanungsKontext.Erstelle([p], dienste: [new DienstEintrag(D(2027, 1, 5), Diensttyp.Gyn, 1)]);
        var w = WeicheRegeln.Pruefe(ctx, p, new DienstSlot(D(2027, 3, 1), Diensttyp.Gyn));
        Assert.Contains(w, v => v.Meldung.Contains("mit 1 Dienst überschritten"));
        Assert.Equal("2 Diensten", WeicheRegeln.DiensteText(2));
    }

    [Fact]
    public void UI031_ZeitraumUndAusschlusstext()
    {
        Assert.Equal("16.01.2027", Texte.Zeitraum(D(2027, 1, 16), D(2027, 1, 16)));
        Assert.Equal("16.01.–18.01.2027", Texte.Zeitraum(D(2027, 1, 16), D(2027, 1, 18)));
        Assert.Equal("keine aktive Person vorhanden", new KandidatenErgebnis([], new Dictionary<RegelCode, int>()).AusschlussText());
    }

    [Fact]
    public void UI027_HinweiseWerdenJePersonUndArtZusammengefasst()
    {
        var hinweise = new[]
        {
            new PlanungsHinweisDto(D(2027, 1, 23), Diensttyp.Gyn, 1, HinweisArt.UeberMaximum, "SCHMIDT", "x"),
            new PlanungsHinweisDto(D(2027, 1, 26), Diensttyp.Geburtshilfe, 2, HinweisArt.UeberMaximum, "SCHMIDT", "x"),
            new PlanungsHinweisDto(D(2027, 1, 5), Diensttyp.Gyn, 3, HinweisArt.Offen, null, "a"),
            new PlanungsHinweisDto(D(2027, 1, 6), Diensttyp.Gyn, 4, HinweisArt.Offen, null, "b"),
            new PlanungsHinweisDto(D(2027, 1, 7), Diensttyp.Gyn, 5, HinweisArt.Konflikt, "WAG", "WAG hat am 07.01.2027 Urlaub."),
        };
        var gruppen = PlanungsHinweisGruppe.Gruppiere(hinweise);
        Assert.Equal(3, gruppen.Count);
        Assert.Equal(HinweisArt.Konflikt, gruppen[0].Art);
        Assert.Equal("2 Dienste OFFEN: 05.01., 06.01.", gruppen[1].Text);
        Assert.Equal("SCHMIDT: über Monatsmaximum eingeplant (Mehrbedarf) (23.01., 26.01.)", gruppen[2].Text);
        Assert.Equal(D(2027, 1, 23), gruppen[2].ErsterTag);
        Assert.DoesNotContain(gruppen, g => g.Text.Contains("Überbesetzung"));
    }
}

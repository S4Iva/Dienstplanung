using Dienstplan.Application.Interfaces;
using Dienstplan.Domain.Entities;
using Dienstplan.Planning.Fairness;
using Dienstplan.Planning.Planner;

namespace Dienstplan.Application.Services;

/// <summary>Lädt alle für Planung und Regelprüfung eines Monats relevanten Daten.</summary>
public sealed class KontextLader(IPersonRepository personen, IAbsenceRepository abwesenheiten, IHolidayRepository feiertage, IPlanRepository plaene, SaldoService saldo)
{
    /// <summary>Puffer über Monats-/Jahresgrenzen hinweg (Ruhetag, Folgewochenende).</summary>
    private const int PufferTage = 14;

    public sealed record Daten(
        List<Person> Personen, List<Absence> Abwesenheiten, List<Holiday> Feiertage, List<Duty> Dienste, IReadOnlyDictionary<int, SaldoStand> SaldoVortrag)
    {
        public PlanungsKontext Kontext(Absence? zusaetzlich = null)
        {
            var ctx = PlanungsKontext.Erstelle(Personen, Abwesenheiten, Feiertage, Dienste.Select(Abbildung.AlsEintrag))
                .MitSaldoVortrag(SaldoVortrag);
            if (zusaetzlich is not null)
                ctx.FuegeAbwesenheitHinzu(zusaetzlich);
            return ctx;
        }
    }

    public async Task<Daten> LadeAsync(int jahr, int monat, CancellationToken ct = default)
    {
        var monatsStart = new DateOnly(jahr, monat, 1);
        var von = new DateOnly(jahr, 1, 1).AddDays(-PufferTage);
        var bis = new DateOnly(jahr, 12, 31).AddDays(PufferTage);
        if (monatsStart.AddMonths(1).AddDays(PufferTage) > bis) bis = monatsStart.AddMonths(1).AddDays(PufferTage);

        return new Daten(
            await personen.GetAllAsync(ct: ct),
            await abwesenheiten.GetImZeitraumAsync(von, bis, ct),
            await feiertage.GetImZeitraumAsync(von, bis, ct),
            await plaene.GetDutiesAsync(von, bis, ct),
            await saldo.VortragAsync(jahr, monat, ct));
    }
}

internal static class Abbildung
{
    public static DienstEintrag AlsEintrag(Duty d) => new(d.Datum, d.Diensttyp, d.PersonId);
}

namespace Dienstplan.Planning.Fairness;

/// <summary>Kumulierter Stand: Summe der anteiligen Sollwerte und der geleisteten Dienste (§26).</summary>
public readonly record struct SaldoStand(decimal Soll, int Dienste)
{
    public decimal Saldo => Dienste - Soll;

    public static SaldoStand operator +(SaldoStand a, SaldoStand b) => new(a.Soll + b.Soll, a.Dienste + b.Dienste);
}

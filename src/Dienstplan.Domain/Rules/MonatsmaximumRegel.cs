namespace Dienstplan.Domain.Rules;

/// <summary>§8.1: Monatsmaximum = floor(4 × Pensum / 100). Weiche Obergrenze.</summary>
public static class MonatsmaximumRegel
{
    public const int DiensteBeiVollzeit = 4;

    public static int Berechne(int pensumProzent) => (int)Math.Floor(DiensteBeiVollzeit * (pensumProzent / 100.0));
}

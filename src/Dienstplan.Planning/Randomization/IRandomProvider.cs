namespace Dienstplan.Planning.Randomization;

/// <summary>Abstrahierter Zufallsdienst (§13) – austauschbar in Tests.</summary>
public interface IRandomProvider
{
    int Seed { get; }

    /// <summary>Liefert eine Zahl im Bereich [0, maxExclusive).</summary>
    int Next(int maxExclusive);
}

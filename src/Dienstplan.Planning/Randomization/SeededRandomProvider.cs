namespace Dienstplan.Planning.Randomization;

/// <summary>
/// Deterministischer Zufallsgenerator (SplitMix64). Unabhängig von System.Random,
/// damit gespeicherte Seeds auch über .NET-Versionen hinweg dasselbe Ergebnis liefern.
/// </summary>
public sealed class SeededRandomProvider : IRandomProvider
{
    private ulong _state;

    public SeededRandomProvider(int seed)
    {
        Seed = seed;
        _state = unchecked((ulong)seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL);
    }

    public int Seed { get; }

    public int Next(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);
        return (int)(NextUInt64() % (ulong)maxExclusive);
    }

    private ulong NextUInt64()
    {
        unchecked
        {
            _state += 0x9E3779B97F4A7C15UL;
            var z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }

    public static int NeuerSeed() => Random.Shared.Next(1, int.MaxValue);
}

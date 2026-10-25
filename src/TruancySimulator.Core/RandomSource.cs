namespace TruancySimulator;

public sealed class RandomSource(int seed) : IRandomSource
{
    private readonly Random random = new(seed);

    public int Next(int exclusiveMaximum) => random.Next(exclusiveMaximum);
}

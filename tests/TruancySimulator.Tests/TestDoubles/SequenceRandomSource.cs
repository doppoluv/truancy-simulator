namespace TruancySimulator.Tests.TestDoubles;

internal sealed class SequenceRandomSource(params int[] values) : IRandomSource
{
    private readonly Queue<int> remaining = new(values);
    public List<int> RequestedBounds { get; } = [];
    public int RemainingCount => remaining.Count;

    public int Next(int exclusiveMaximum)
    {
        RequestedBounds.Add(exclusiveMaximum);
        if (remaining.Count == 0)
        {
            throw new InvalidOperationException("Незапланированный запрос случайного числа.");
        }

        var value = remaining.Dequeue();
        if (value < 0 || value >= exclusiveMaximum)
        {
            throw new InvalidOperationException("Заданное число выходит за диапазон Next.");
        }

        return value;
    }
}

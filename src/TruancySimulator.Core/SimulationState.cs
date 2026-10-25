namespace TruancySimulator;

public sealed record SimulationState(int Pleasure, int DaysStarted, bool Expelled)
{
    public double AveragePleasure => DaysStarted == 0 ? 0 : (double)Pleasure / DaysStarted;
}

namespace TruancySimulator.Hosting;

public sealed record SimulationOptions(TimeSpan DayInterval, int? LastDay = null);

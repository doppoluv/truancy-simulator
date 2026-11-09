namespace TruancySimulator.Postgres;

public sealed class SemesterSession
{
    public Guid Id { get; }
    public int Seed { get; }
    public TeacherRule[] Rules { get; }
    public DaySimulator Simulator { get; }

    public SemesterSession(Guid id, int seed)
    {
        var random = new RandomSource(seed);

        Id = id;
        Seed = seed;
        Rules = new TeacherRuleFactory(random).CreateRules();
        Simulator = new DaySimulator(Rules, random, new StudentStrategy());
    }
}

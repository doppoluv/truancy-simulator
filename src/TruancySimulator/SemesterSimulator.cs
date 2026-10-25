namespace TruancySimulator;

public sealed record SemesterResult(int Pleasure, int DaysStarted, bool Expelled)
{
    public int? ExpulsionDay => Expelled ? DaysStarted : null;
    public double AveragePleasure => (double)Pleasure / Semester.Days;
}

public sealed class SemesterSimulator
{
    private readonly TeacherRule[] teachers;
    private readonly IRandomSource random;

    public SemesterSimulator(IEnumerable<TeacherRule> teachers, IRandomSource random)
    {
        this.teachers = teachers.ToArray();
        if (this.teachers.Length != Semester.SubjectCount || this.teachers.Any(rule => rule is null))
        {
            throw new ArgumentException("Нужны правила для всех преподавателей.", nameof(teachers));
        }

        this.random = random;
    }

    public SemesterResult Run(IStudentStrategy strategy)
    {
        var simulator = new DaySimulator(teachers, random, strategy);
        while (simulator.State.DaysStarted < Semester.Days && !simulator.State.Expelled)
        {
            simulator.AdvanceDay();
        }

        var state = simulator.State;
        return new SemesterResult(state.Pleasure, state.DaysStarted, state.Expelled);
    }
}

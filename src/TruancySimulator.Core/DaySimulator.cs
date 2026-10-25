namespace TruancySimulator;

public sealed class DaySimulator
{
    private readonly TeacherRule[] teachers;
    private readonly IRandomSource random;
    private readonly IStudentStrategy strategy;
    private DayObservation yesterday = DayObservation.Empty;

    public SimulationState State { get; private set; } = new(0, 0, false);

    public DaySimulator(IEnumerable<TeacherRule> teachers, IRandomSource random, IStudentStrategy strategy)
    {
        this.teachers = teachers.ToArray();
        if (this.teachers.Length != Semester.SubjectCount || this.teachers.Any(rule => rule is null))
        {
            throw new ArgumentException("Нужны правила для всех преподавателей.", nameof(teachers));
        }

        this.random = random;
        this.strategy = strategy;
        strategy.Reset();
    }

    public SimulationState AdvanceDay()
    {
        if (State.Expelled) {
            return State;
        }

        var day = checked(State.DaysStarted + 1);
        var pleasure = checked(State.Pleasure + 1); // пирожок
        var attend = new bool[Semester.SubjectCount];

        for (var subject = 0; subject < Semester.SubjectCount; subject++) {
            attend[subject] = strategy.ShouldAttend((Subject)subject, day, pleasure, yesterday);
        }

        var asked = new bool[Semester.SubjectCount];
        for (var subject = 0; subject < Semester.SubjectCount; subject++)
        {
            asked[subject] = teachers[subject].Ask(yesterday, random);
            if (!attend[subject])
            {
                if (asked[subject]) {
                    return State = new SimulationState(0, day, true);
                }

                pleasure = checked(pleasure + 1);
            }
        }

        var today = new DayObservation(asked);
        strategy.Observe(yesterday, today);
        yesterday = today;

        return State = new SimulationState(pleasure, day, false);
    }
}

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
        strategy.Reset();
        var yesterday = DayObservation.Empty;
        var pleasure = 0;

        for (var day = 1; day <= Semester.Days; day++)
        {
            pleasure++; // пирожок
            var attend = new bool[Semester.SubjectCount];
            for (var subject = 0; subject < Semester.SubjectCount; subject++)
            {
                attend[subject] = strategy.ShouldAttend((Subject)subject, day, pleasure, yesterday);
            }

            var asked = new bool[Semester.SubjectCount];
            for (var subject = 0; subject < Semester.SubjectCount; subject++)
            {
                asked[subject] = teachers[subject].Ask(yesterday, random);
                if (!attend[subject])
                {
                    if (asked[subject]) {
                        return new SemesterResult(0, day, true);
                    }

                    pleasure++;
                }
            }

            var today = new DayObservation(asked);
            strategy.Observe(yesterday, today);
            yesterday = today;
        }

        return new SemesterResult(pleasure, Semester.Days, false);
    }
}

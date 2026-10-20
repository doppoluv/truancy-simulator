namespace TruancySimulator;

public sealed class DayObservation
{
    private readonly bool[] asked;

    public DayObservation(IEnumerable<bool> asked)
    {
        this.asked = asked.ToArray();
        if (this.asked.Length != Semester.SubjectCount)
        {
            throw new ArgumentException("Нужны результаты по всем предметам.", nameof(asked));
        }
    }

    public bool this[Subject subject] => asked[(int)subject];

    public static DayObservation Empty => new(new bool[Semester.SubjectCount]);
}

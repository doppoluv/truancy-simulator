namespace TruancySimulator;

public enum RuleKind
{
    Random,
    Copy,
    Xor
}

public sealed class TeacherRule
{
    public RuleKind Kind { get; }
    public Subject A { get; }
    public Subject B { get; }

    public TeacherRule(RuleKind kind, Subject a = default, Subject b = default)
    {
        if (!Enum.IsDefined(kind) || !Enum.IsDefined(a) || !Enum.IsDefined(b))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), "Неизвестное правило или предмет.");
        }

        if (kind == RuleKind.Xor && a == b)
        {
            throw new ArgumentException("Для XOR нужны разные предметы.");
        }

        Kind = kind;
        A = a;
        B = b;
    }

    public double QuestionProbability(DayObservation yesterday) => Kind switch
    {
        RuleKind.Random => 0.5,
        RuleKind.Copy => yesterday[A] ? 1.0 : 0.0,
        RuleKind.Xor => yesterday[A] ^ yesterday[B] ? 1.0 : 0.0,
        _ => throw new InvalidOperationException("Неизвестное правило.")
    };

    public bool Ask(DayObservation yesterday, IRandomSource random) =>
        Kind == RuleKind.Random ? random.Next(2) == 1 : QuestionProbability(yesterday) == 1.0;

    public static TeacherRule Generate(IRandomSource random)
    {
        var kind = (RuleKind)random.Next(3);
        if (kind == RuleKind.Random)
        {
            return new TeacherRule(kind);
        }

        var a = random.Next(Semester.SubjectCount);
        if (kind == RuleKind.Copy)
        {
            return new TeacherRule(kind, (Subject)a);
        }

        var b = random.Next(Semester.SubjectCount - 1);
        if (b >= a)
        {
            b++;
        }

        return new TeacherRule(kind, (Subject)a, (Subject)b);
    }
}

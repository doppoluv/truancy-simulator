namespace TruancySimulator;

public sealed class StudentStrategy : IStudentStrategy
{

    private readonly TeacherRule[] hypotheses;
    private readonly double[] initialWeights;
    private readonly double[][] logWeights;

    public StudentStrategy()
    {
        var rules = new List<TeacherRule> {new(RuleKind.Random)};
        var priors = new List<double> {1.0 / 3};

        foreach (var a in Enum.GetValues<Subject>())
        {
            rules.Add(new TeacherRule(RuleKind.Copy, a));
            priors.Add(1.0 / 18);
        }

        for (var a = 0; a < Semester.SubjectCount; a++)
        {
            for (var b = a + 1; b < Semester.SubjectCount; b++)
            {
                rules.Add(new TeacherRule(RuleKind.Xor, (Subject)a, (Subject)b));
                priors.Add(1.0 / 45);
            }
        }

        hypotheses = rules.ToArray();
        initialWeights = priors.ToArray();
        logWeights = new double[Semester.SubjectCount][];
        Reset();
    }

    public void Reset()
    {
        for (var subject = 0; subject < Semester.SubjectCount; subject++)
        {
            logWeights[subject] = initialWeights.Select(weight => Math.Log(weight)).ToArray();
        }
    }

    public double PredictQuestionProbability(Subject subject, DayObservation yesterday)
    {
        double probability = 0;
        for (var i = 0; i < hypotheses.Length; i++)
        {
            probability += Math.Exp(logWeights[(int)subject][i]) * hypotheses[i].QuestionProbability(yesterday);
        }

        return probability;
    }

    public bool ShouldAttend(Subject subject, int day, int pleasure, DayObservation yesterday)
    {
        var remainingPies = Semester.Days - day;
        var threshold = 1.0 / ((double)pleasure + remainingPies + 1);

        return PredictQuestionProbability(subject, yesterday) >= threshold;
    }

    public void Observe(DayObservation yesterday, DayObservation today)
    {
        foreach (var subject in Enum.GetValues<Subject>())
        {
            var subjectWeights = logWeights[(int)subject];

            for (var i = 0; i < hypotheses.Length; i++)
            {
                var probability = hypotheses[i].QuestionProbability(yesterday);
                var likelihood = today[subject] ? probability : 1 - probability;
                subjectWeights[i] += Math.Log(likelihood);
            }

            var maximum = subjectWeights.Max();
            var total = subjectWeights.Sum(weight => Math.Exp(weight - maximum));
            var logTotal = Math.Log(total);

            for (var i = 0; i < subjectWeights.Length; i++)
            {
                subjectWeights[i] = subjectWeights[i] - maximum - logTotal;
            }
        }
    }
}

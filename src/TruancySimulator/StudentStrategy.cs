namespace TruancySimulator;

public sealed class BayesianStudentStrategy : IStudentStrategy
{
    private const double CautionFactor = 2.0;

    private readonly TeacherRule[] hypotheses;
    private readonly double[] initialWeights;
    private readonly double[][] weights;

    public BayesianStudentStrategy()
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
        weights = new double[Semester.SubjectCount][];
        Reset();
    }

    public void Reset()
    {
        for (var subject = 0; subject < Semester.SubjectCount; subject++)
        {
            weights[subject] = (double[])initialWeights.Clone();
        }
    }

    public double PredictQuestionProbability(Subject subject, DayObservation yesterday)
    {
        double probability = 0;
        for (var i = 0; i < hypotheses.Length; i++)
        {
            probability += weights[(int)subject][i] * hypotheses[i].QuestionProbability(yesterday);
        }

        return probability;
    }

    public bool ShouldAttend(Subject subject, int day, int pleasure, DayObservation yesterday)
    {
        var remainingPies = Semester.Days - day;
        var threshold = 1.0 / (CautionFactor * (pleasure + remainingPies + 1));

        return PredictQuestionProbability(subject, yesterday) >= threshold;
    }

    public void Observe(DayObservation yesterday, DayObservation today)
    {
        foreach (var subject in Enum.GetValues<Subject>())
        {
            var subjectWeights = weights[(int)subject];
            double total = 0;

            for (var i = 0; i < hypotheses.Length; i++)
            {
                var probability = hypotheses[i].QuestionProbability(yesterday);
                subjectWeights[i] *= today[subject] ? probability : 1 - probability;
                total += subjectWeights[i];
            }

            for (var i = 0; i < subjectWeights.Length; i++)
            {
                subjectWeights[i] /= total;
            }
        }
    }
}

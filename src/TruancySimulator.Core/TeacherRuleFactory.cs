namespace TruancySimulator;

public sealed class TeacherRuleFactory(IRandomSource random)
{
    public TeacherRule[] CreateRules() => Enumerable.Range(0, Semester.SubjectCount)
        .Select(_ => TeacherRule.Generate(random)).ToArray();
}

namespace TruancySimulator.Tests;

public static class TestData
{
    public static IEnumerable<object[]> Subjects =>
        Enum.GetValues<Subject>().Select(subject => new object[] { subject });

    public static DayObservation Observation(params Subject[] asked) =>
        new(Enum.GetValues<Subject>().Select(subject => asked.Contains(subject)));

    public static TeacherRule[] QuietTeachers() =>
        Enum.GetValues<Subject>().Select(subject => new TeacherRule(RuleKind.Copy, subject)).ToArray();
}

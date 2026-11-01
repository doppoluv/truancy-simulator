using TruancySimulator.Tests.TestDoubles;

namespace TruancySimulator.Tests;

public sealed class TeacherRuleTests
{
    [Fact]
    public void Ask_RandomRule_FollowsControlledSequence()
    {
        var random = new SequenceRandomSource(0, 1, 1, 0);
        var rule = new TeacherRule(RuleKind.Random);

        Assert.Equal(0.5, rule.QuestionProbability(DayObservation.Empty));
        Assert.False(rule.Ask(DayObservation.Empty, random));
        Assert.True(rule.Ask(DayObservation.Empty, random));
        Assert.True(rule.Ask(DayObservation.Empty, random));
        Assert.False(rule.Ask(DayObservation.Empty, random));
        Assert.Equal(new[] { 2, 2, 2, 2 }, random.RequestedBounds);
        Assert.Equal(0, random.RemainingCount);
    }

    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void Ask_CopyRule_ReturnsYesterdayResultForSelectedSubject(Subject source)
    {
        var random = new SequenceRandomSource();
        var rule = new TeacherRule(RuleKind.Copy, source);
        var others = Enum.GetValues<Subject>().Where(subject => subject != source).ToArray();

        Assert.True(rule.Ask(TestData.Observation(source), random));
        Assert.Equal(1.0, rule.QuestionProbability(TestData.Observation(source)));
        Assert.False(rule.Ask(TestData.Observation(others), random));
        Assert.Equal(0.0, rule.QuestionProbability(TestData.Observation(others)));
        Assert.Empty(random.RequestedBounds);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    public void Ask_XorRule_ReturnsTrueWhenExactlyOneSourceWasAsked(bool a, bool b, bool expected)
    {
        var yesterday = new DayObservation([true, a, true, true, b, true]);
        var rule = new TeacherRule(RuleKind.Xor, Subject.LinearAlgebra, Subject.Physics);
        var random = new SequenceRandomSource();

        Assert.Equal(expected, rule.Ask(yesterday, random));
        Assert.Equal(expected ? 1.0 : 0.0, rule.QuestionProbability(yesterday));
        Assert.Empty(random.RequestedBounds);
    }

    [Fact]
    public void Ask_DeterministicRuleOnFirstDay_ReturnsFalse()
    {
        var random = new SequenceRandomSource();

        foreach (var a in Enum.GetValues<Subject>())
        {
            Assert.False(new TeacherRule(RuleKind.Copy, a).Ask(DayObservation.Empty, random));
            foreach (var b in Enum.GetValues<Subject>().Where(b => b != a)) {
                Assert.False(new TeacherRule(RuleKind.Xor, a, b).Ask(DayObservation.Empty, random));
            }
        }
    }

    [Fact]
    public void Generate_RandomRule_RequestsOnlyRuleKind()
    {
        var random = new SequenceRandomSource(0);

        var rule = TeacherRule.Generate(random);

        Assert.Equal(RuleKind.Random, rule.Kind);
        Assert.Equal(new[] { 3 }, random.RequestedBounds);
    }

    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void Generate_CopyRule_UsesSelectedSourceSubject(Subject source)
    {
        var random = new SequenceRandomSource(1, (int)source);

        var rule = TeacherRule.Generate(random);

        Assert.Equal(RuleKind.Copy, rule.Kind);
        Assert.Equal(source, rule.A);
        Assert.Equal(new[] { 3, 6 }, random.RequestedBounds);
    }

    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void Generate_XorRule_AllowsEachOtherSubjectAsSecondSource(Subject a)
    {
        var selected = new HashSet<Subject>();
        for (var b = 0; b < 5; b++)
        {
            var random = new SequenceRandomSource(2, (int)a, b);
            var rule = TeacherRule.Generate(random);

            Assert.Equal(RuleKind.Xor, rule.Kind);
            Assert.Equal(a, rule.A);
            Assert.NotEqual(a, rule.B);
            Assert.True(selected.Add(rule.B));
            Assert.Equal(new[] { 3, 6, 5 }, random.RequestedBounds);
        }

        Assert.True(selected.SetEquals(Enum.GetValues<Subject>().Where(subject => subject != a)));
    }

    [Fact]
    public void Constructor_XorWithIdenticalSubjects_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new TeacherRule(RuleKind.Xor, Subject.Physics, Subject.Physics));
    }

    [Fact]
    public void CreateRules_ControlledSequence_CreatesSixRulesWithExpectedKindsAndSources()
    {
        var random = new SequenceRandomSource(0, 1, 4, 2, 0, 0, 0, 1, 5, 2, 5, 4);

        var rules = new TeacherRuleFactory(random).CreateRules();

        Assert.Equal(6, rules.Length);
        Assert.Equal(new[] { RuleKind.Random, RuleKind.Copy, RuleKind.Xor, RuleKind.Random, RuleKind.Copy, RuleKind.Xor }, rules.Select(rule => rule.Kind));
        Assert.Equal(Subject.Physics, rules[1].A);
        Assert.Equal(Subject.MathematicalAnalysis, rules[2].A);
        Assert.Equal(Subject.LinearAlgebra, rules[2].B);
        Assert.Equal(Subject.English, rules[4].A);
        Assert.Equal(Subject.English, rules[5].A);
        Assert.Equal(Subject.Physics, rules[5].B);
        Assert.Equal(0, random.RemainingCount);
    }
}

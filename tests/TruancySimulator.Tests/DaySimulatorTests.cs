using TruancySimulator.Tests.TestDoubles;

namespace TruancySimulator.Tests;

public sealed class DaySimulatorTests
{
    [Theory]
    [InlineData(true, false, 1, false)]
    [InlineData(true, true, 1, false)]
    [InlineData(false, false, 2, false)]
    [InlineData(false, true, 0, true)]
    public void AdvanceDay_AttendanceAndQuestion_VariesScoreAndExpelsOnlyForMissedQuestion(bool attend,bool asked, int expectedPleasure, bool expectedExpelled)
    {
        var teachers = TestData.QuietTeachers();
        teachers[0] = new TeacherRule(RuleKind.Random);
        var random = new SequenceRandomSource(asked ? 1 : 0);
        var strategy = new RecordingStrategy((subject, _, _, _) => subject != Subject.MathematicalAnalysis || attend);
        var simulator = new DaySimulator(teachers, random, strategy);

        var result = simulator.AdvanceDay();

        Assert.Equal(new SimulationState(expectedPleasure, 1, expectedExpelled), result);
        Assert.Equal((double)expectedPleasure, result.AveragePleasure);
        Assert.Equal(expectedExpelled ? 0 : 1, strategy.Observations.Count);
        Assert.Equal(0, random.RemainingCount);
    }

    [Fact]
    public void AdvanceDay_BeforeLessons_AllDecisionsUsePostPieScoreAndSameHistory()
    {
        var strategy = new RecordingStrategy(false);
        var simulator = new DaySimulator(TestData.QuietTeachers(), new SequenceRandomSource(), strategy);

        simulator.AdvanceDay();
        simulator.AdvanceDay();

        Assert.Equal(1, strategy.ResetCount);
        Assert.Equal(12, strategy.Decisions.Count);
        Assert.Equal(Enum.GetValues<Subject>(), strategy.Decisions.Take(6).Select(request => request.Subject));
        Assert.All(strategy.Decisions.Take(6), request =>
        {
            Assert.Equal(1, request.Day);
            Assert.Equal(1, request.Pleasure);
            Assert.Same(strategy.Decisions[0].Yesterday, request.Yesterday);
        });
        Assert.All(strategy.Decisions.Skip(6), request =>
        {
            Assert.Equal(2, request.Day);
            Assert.Equal(8, request.Pleasure);
            Assert.Same(strategy.Observations[0].Today, request.Yesterday);
        });
        Assert.Equal(14, simulator.State.Pleasure);
    }

    [Fact]
    public void AdvanceDay_TeacherCopiesMath_UsesPreviousDayMathResult()
    {
        var teachers = Enumerable.Range(0, 6).Select(_ => new TeacherRule(RuleKind.Copy, Subject.MathematicalAnalysis)).ToArray();
        teachers[0] = new TeacherRule(RuleKind.Random);
        var strategy = new RecordingStrategy(true);
        var simulator = new DaySimulator(teachers, new SequenceRandomSource(1, 0, 1), strategy);

        simulator.AdvanceDay();
        simulator.AdvanceDay();
        simulator.AdvanceDay();

        var first = strategy.Observations[0];
        var second = strategy.Observations[1];
        var third = strategy.Observations[2];
        Assert.All(Enum.GetValues<Subject>(), subject => Assert.False(first.Yesterday[subject]));
        Assert.True(first.Today[Subject.MathematicalAnalysis]);
        Assert.False(second.Today[Subject.MathematicalAnalysis]);

        foreach (var subject in Enum.GetValues<Subject>().Skip(1))
        {
            Assert.False(first.Today[subject]);
            Assert.True(second.Today[subject]);
            Assert.False(third.Today[subject]);
        }

        Assert.Same(first.Today, second.Yesterday);
        Assert.Same(second.Today, third.Yesterday);
    }

    [Fact]
    public void AdvanceDay_AskedDuringSkippedLesson_ClearsScoreAndStopsSimulation()
    {
        var teachers = Enumerable.Range(0, 6).Select(_ => new TeacherRule(RuleKind.Random)).ToArray();
        var random = new SequenceRandomSource(0, 0, 0, 0, 0, 0, 0, 1);
        var strategy = new RecordingStrategy(false);
        var simulator = new DaySimulator(teachers, random, strategy);
        var first = simulator.AdvanceDay();

        var expelled = simulator.AdvanceDay();
        var after = simulator.AdvanceDay();

        Assert.Equal(new SimulationState(7, 1, false), first);
        Assert.Equal(new SimulationState(0, 2, true), expelled);
        Assert.Equal(0, expelled.AveragePleasure);
        Assert.Same(expelled, after);
        Assert.Equal(8, random.RequestedBounds.Count);
        Assert.Equal(12, strategy.Decisions.Count);
        Assert.Single(strategy.Observations);
    }

    [Fact]
    public void AdvanceDay_AfterHundredDays_ContinuesWithSameStrategy()
    {
        var strategy = new RecordingStrategy(true);
        var simulator = new DaySimulator(TestData.QuietTeachers(), new SequenceRandomSource(), strategy);
        Assert.Equal(0, simulator.State.AveragePleasure);

        for (var day = 0; day < 101; day++)
        {
            simulator.AdvanceDay();
        }

        Assert.Equal(new SimulationState(101, 101, false), simulator.State);
        Assert.Equal(1, simulator.State.AveragePleasure);
        Assert.Equal(1, strategy.ResetCount);
        Assert.Equal(101, strategy.Observations.Count);
    }
}

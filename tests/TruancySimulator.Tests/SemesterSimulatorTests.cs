using TruancySimulator.Tests.TestDoubles;

namespace TruancySimulator.Tests;

public sealed class SemesterSimulatorTests
{
    [Fact]
    public void Run_AlwaysAttending_EarnsHundredPointsInHundredDays()
    {
        var random = new SequenceRandomSource(Enumerable.Repeat(1, 600).ToArray());
        var teachers = Enumerable.Range(0, 6).Select(_ => new TeacherRule(RuleKind.Random)).ToArray();
        var strategy = new RecordingStrategy(true);

        var result = new SemesterSimulator(teachers, random).Run(strategy);

        Assert.Equal(new SemesterResult(100, 100, false), result);
        Assert.Equal(1, result.AveragePleasure);
        Assert.Null(result.ExpulsionDay);
        Assert.Equal(600, random.RequestedBounds.Count);
        Assert.Equal(100, strategy.Observations.Count);
    }

    [Fact]
    public void Run_AlwaysSkippingWithoutQuestions_EarnsSevenHundredPoints()
    {
        var result = new SemesterSimulator(TestData.QuietTeachers(), new SequenceRandomSource()).Run(new RecordingStrategy(false));

        Assert.Equal(new SemesterResult(700, 100, false), result);
        Assert.Equal(7, result.AveragePleasure);
    }

    [Fact]
    public void Run_AskedDuringSkippedLesson_EndsSemesterWithZeroPoints()
    {
        var teachers = Enumerable.Range(0, 6).Select(_ => new TeacherRule(RuleKind.Random)).ToArray();
        var random = new SequenceRandomSource(0, 0, 0, 0, 0, 0, 1);
        var strategy = new RecordingStrategy(false);

        var result = new SemesterSimulator(teachers, random).Run(strategy);

        Assert.Equal(new SemesterResult(0, 2, true), result);
        Assert.Equal(2, result.ExpulsionDay);
        Assert.Equal(0, result.AveragePleasure);
        Assert.Equal(7, random.RequestedBounds.Count);
        Assert.Equal(12, strategy.Decisions.Count);
        Assert.Single(strategy.Observations);
    }
}

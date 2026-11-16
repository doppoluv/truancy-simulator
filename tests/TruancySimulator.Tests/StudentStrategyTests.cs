namespace TruancySimulator.Tests;

public sealed class StudentStrategyTests
{
    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void ShouldAttend_EmptyHistory_AttendsEverySubject(Subject subject)
    {
        var strategy = new StudentStrategy();

        Assert.Equal(1.0 / 6, strategy.PredictQuestionProbability(subject, DayObservation.Empty), 12);
        Assert.True(strategy.ShouldAttend(subject, 1, 1, DayObservation.Empty));
    }

    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void ShouldAttend_FiveQuietDays_StartsSkippingOnDaySix(Subject subject)
    {
        var strategy = new StudentStrategy();

        for (var day = 1; day <= 5; day++)
        {
            Assert.True(strategy.ShouldAttend(subject, day, day, DayObservation.Empty));
            strategy.Observe(DayObservation.Empty, DayObservation.Empty);
        }

        Assert.Equal(1.0 / 130, strategy.PredictQuestionProbability(subject, DayObservation.Empty), 12);
        Assert.False(strategy.ShouldAttend(subject, 6, 6, DayObservation.Empty));
    }

    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void ShouldAttend_AlwaysAsked_AttendsWithHalfQuestionProbability(Subject subject)
    {
        var strategy = new StudentStrategy();
        var yesterday = DayObservation.Empty;
        var today = TestData.Observation(Enum.GetValues<Subject>());

        for (var day = 1; day <= 20; day++)
        {
            strategy.Observe(yesterday, today);
            yesterday = today;
        }

        Assert.Equal(0.5, strategy.PredictQuestionProbability(subject, yesterday), 12);
        Assert.True(strategy.ShouldAttend(subject, 21, 21, yesterday));
    }

    [Fact]
    public void PredictQuestionProbability_MixedHistoryAfterQuestionOnQuietYesterday_ReturnsOneHalf()
    {
        var strategy = new StudentStrategy();
        var allAsked = TestData.Observation(Enum.GetValues<Subject>());

        strategy.Observe(DayObservation.Empty, DayObservation.Empty);
        Assert.Equal(0.1, strategy.PredictQuestionProbability(Subject.Physics, DayObservation.Empty), 12);

        strategy.Observe(DayObservation.Empty, allAsked);
        strategy.Observe(allAsked, DayObservation.Empty);
        strategy.Observe(DayObservation.Empty, allAsked);

        foreach (var subject in Enum.GetValues<Subject>())
        {
            Assert.Equal(0.5, strategy.PredictQuestionProbability(subject, allAsked), 12);
            Assert.True(strategy.ShouldAttend(subject, 5, 5, allAsked));
        }
    }

    [Theory]
    [MemberData(nameof(TestData.Subjects), MemberType = typeof(TestData))]
    public void ShouldAttend_OnlyOneSubjectWasAsked_AttendsOnlyThatSubjectAfterQuietDays(Subject askedSubject)
    {
        var strategy = new StudentStrategy();
        strategy.Observe(DayObservation.Empty, TestData.Observation(askedSubject));
        strategy.Observe(TestData.Observation(askedSubject), DayObservation.Empty);

        for (var i = 0; i < 4; i++)
        {
            strategy.Observe(DayObservation.Empty, DayObservation.Empty);
        }

        foreach (var subject in Enum.GetValues<Subject>())
        {
            Assert.Equal(subject == askedSubject, strategy.ShouldAttend(subject, 7, 7, DayObservation.Empty));
        }
        Assert.Equal(0.5, strategy.PredictQuestionProbability(askedSubject, DayObservation.Empty), 12);
    }

    [Fact]
    public void ShouldAttend_QuestionsFollowYesterdayMath_AttendsWhenMathWasAsked()
    {
        var strategy = new StudentStrategy();
        var yesterday = DayObservation.Empty;
        var onlyMath = TestData.Observation(Subject.MathematicalAnalysis);
        var allExceptMath = TestData.Observation(Enum.GetValues<Subject>().Skip(1).ToArray());

        for (var day = 1; day <= 40; day++)
        {
            var today = day % 2 == 1 ? onlyMath : allExceptMath;
            strategy.Observe(yesterday, today);
            yesterday = today;
        }

        Assert.False(strategy.ShouldAttend(Subject.Physics, 41, 41, yesterday));
        Assert.InRange(strategy.PredictQuestionProbability(Subject.Physics, yesterday), 0, 1e-9);

        strategy.Observe(yesterday, onlyMath);
        Assert.True(strategy.ShouldAttend(Subject.Physics, 42, 42, onlyMath));
        Assert.InRange(strategy.PredictQuestionProbability(Subject.Physics, onlyMath), 1 - 1e-9, 1);
    }

    [Fact]
    public void ShouldAttend_SameRiskAtDifferentDaysAndScores_AttendsWhenRiskReachesThreshold()
    {
        var strategy = new StudentStrategy();
        for (var i = 0; i < 5; i++)
        {
            strategy.Observe(DayObservation.Empty, DayObservation.Empty);
        }

        Assert.True(strategy.ShouldAttend(Subject.Physics, 6, 100, DayObservation.Empty));
        Assert.False(strategy.ShouldAttend(Subject.Physics, 100, 100, DayObservation.Empty));
        Assert.True(strategy.ShouldAttend(Subject.Physics, 100, 200, DayObservation.Empty));
    }

    [Fact]
    public void ShouldAttend_AfterHundredDays_DoesNotCountNegativeFuturePies()
    {
        var strategy = new StudentStrategy();
        for (var i = 0; i < 5; i++)
        {
            strategy.Observe(DayObservation.Empty, DayObservation.Empty);
        }

        Assert.True(strategy.ShouldAttend(Subject.Physics, 150, 150, DayObservation.Empty));
    }

    [Fact]
    public void Reset_AfterLearning_RestoresInitialForecastForEverySubject()
    {
        var strategy = new StudentStrategy();
        strategy.Observe(DayObservation.Empty, TestData.Observation(Enum.GetValues<Subject>()));

        strategy.Reset();

        foreach (var subject in Enum.GetValues<Subject>())
        {
            Assert.Equal(1.0 / 6, strategy.PredictQuestionProbability(subject, DayObservation.Empty), 12);
            Assert.True(strategy.ShouldAttend(subject, 1, 1, DayObservation.Empty));
        }
    }

    [Fact]
    public void PredictQuestionProbability_QuestionAfterLongQuietHistory_ReturnsOneHalf()
    {
        var strategy = new StudentStrategy();
        for (var i = 0; i < 6000; i++)
        {
            strategy.Observe(DayObservation.Empty, DayObservation.Empty);
        }
        strategy.Observe(DayObservation.Empty, TestData.Observation(Enum.GetValues<Subject>()));

        foreach (var subject in Enum.GetValues<Subject>())
        {
            Assert.Equal(0.5, strategy.PredictQuestionProbability(subject, DayObservation.Empty), 12);
        }
    }
}

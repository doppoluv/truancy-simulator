namespace TruancySimulator.Tests;

public sealed class DayObservationTests
{
    [Fact]
    public void Constructor_InputArrayChanges_ObservationKeepsOriginalValues()
    {
        var values = new bool[6];
        var observation = new DayObservation(values);

        values[(int)Subject.Physics] = true;

        Assert.False(observation[Subject.Physics]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(7)]
    public void Constructor_InvalidSubjectCount_ThrowsArgumentException(int count)
    {
        Assert.Throws<ArgumentException>(() => new DayObservation(new bool[count]));
    }
}

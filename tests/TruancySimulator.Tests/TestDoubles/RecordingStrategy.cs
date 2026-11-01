namespace TruancySimulator.Tests.TestDoubles;

internal sealed record AttendanceRequest(Subject Subject, int Day, int Pleasure, DayObservation Yesterday);

internal sealed class RecordingStrategy(Func<Subject, int, int, DayObservation, bool> decide) : IStudentStrategy
{
    public RecordingStrategy(bool attend) : this((_, _, _, _) => attend) { }

    public int ResetCount { get; private set; }
    public List<AttendanceRequest> Decisions { get; } = [];
    public List<(DayObservation Yesterday, DayObservation Today)> Observations { get; } = [];

    public void Reset()
    {
        ResetCount++;
        Decisions.Clear();
        Observations.Clear();
    }

    public bool ShouldAttend(Subject subject, int day, int pleasure, DayObservation yesterday)
    {
        Decisions.Add(new AttendanceRequest(subject, day, pleasure, yesterday));
        return decide(subject, day, pleasure, yesterday);
    }

    public void Observe(DayObservation yesterday, DayObservation today) => Observations.Add((yesterday, today));
}

namespace TruancySimulator;

public interface IStudentStrategy
{
    void Reset();
    bool ShouldAttend(Subject subject, int day, int pleasure, DayObservation yesterday);
    void Observe(DayObservation yesterday, DayObservation today);
}

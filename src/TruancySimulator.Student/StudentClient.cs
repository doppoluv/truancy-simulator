using System.Net.Http.Json;
using TruancySimulator.Http;

namespace TruancySimulator.Student;

public sealed class StudentClient(HttpClient http, IStudentStrategy strategy, int firstTeacherPort = 5101, IReadOnlyList<Uri>? teacherUrls = null)
{
    private DayObservation yesterday = DayObservation.Empty;
    private bool started;

    public SimulationState State { get; private set; } = new(0, 0, false);

    public async Task WaitForTeachersAsync(CancellationToken token = default)
    {
        foreach (var subject in Enum.GetValues<Subject>())
        {
            var readyUrl = new Uri(TeacherUrl(subject), "/ready");
            var ready = false;
            for (var attempt = 0; attempt < 50; attempt++)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    using var response = await http.GetAsync(readyUrl, token);
                    if (response.IsSuccessStatusCode)
                    {
                        ready = true;
                        break;
                    }
                }
                catch (HttpRequestException)
                {
                }

                await Task.Delay(200, token);
            }

            if (!ready)
            {
                throw new InvalidOperationException($"Преподаватель {subject} не готов к работе.");
            }
        }
    }

    private Uri TeacherUrl(Subject subject) => teacherUrls is null
        ? new Uri($"http://localhost:{firstTeacherPort + (int)subject}/api/questions")
        : teacherUrls[(int)subject];

    public async Task<SimulationState> AdvanceDayAsync(CancellationToken token = default)
    {
        if (State.Expelled)
        {
            return State;
        }

        if (!started)
        {
            strategy.Reset();
            started = true;
        }

        token.ThrowIfCancellationRequested();
        var day = checked(State.DaysStarted + 1);
        var pleasure = checked(State.Pleasure + 1);
        var attendance = Enum.GetValues<Subject>()
            .Select(subject => strategy.ShouldAttend(subject, day, pleasure, yesterday)).ToArray();
        var asked = new bool[Semester.SubjectCount];

        foreach (var subject in Enum.GetValues<Subject>())
        {
            var index = (int)subject;
            using var response = await http.PostAsJsonAsync(TeacherUrl(subject), new QuestionRequest(day, attendance[index]), token);
            response.EnsureSuccessStatusCode();

            var answer = await response.Content.ReadFromJsonAsync<QuestionResponse>(cancellationToken: token);
            if (answer is null || answer.Day != day || answer.Subject != subject)
            {
                throw new InvalidOperationException($"Преподаватель {subject} вернул неверный результат.");
            }

            asked[index] = answer.Asked;
            if (!attendance[index])
            {
                if (answer.Asked)
                {
                    return State = new SimulationState(0, day, true);
                }

                pleasure = checked(pleasure + 1);
            }
        }

        var today = new DayObservation(asked);
        strategy.Observe(yesterday, today);
        yesterday = today;
        return State = new SimulationState(pleasure, day, false);
    }
}

using System.Net;
using System.Net.Http.Json;
using TruancySimulator.Http;

namespace TruancySimulator.Teacher;

public sealed class TeacherService(
    Subject subject, TeacherRule rule, IRandomSource random,
    HttpClient history, IHistoryPublisher publisher)
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private int lastDay;
    private Guid? sessionId;
    private QuestionResponse? previous;
    private QuestionResponse? pending;

    public async Task<bool> IsReadyAsync(CancellationToken token)
    {
        try
        {
            using var response = await history.GetAsync("health", token);
            return response.IsSuccessStatusCode;
        }
        catch (HttpRequestException)
        {
            return false;
        }
        catch (TaskCanceledException)
        {
            return false;
        }
    }

    public async Task<QuestionResponse?> AskAsync(QuestionRequest request, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if (sessionId is not null && sessionId != request.SessionId)
            {
                return null;
            }

            if (request.Day == lastDay)
            {
                return previous;
            }

            if (request.Day != lastDay + 1) {
                return null;
            }

            if (pending is null)
            {
                var yesterday = await ReadYesterdayAsync(request.SessionId, request.Day, token);
                pending = new QuestionResponse(request.SessionId, request.Day, subject, rule.Ask(yesterday, random));
                sessionId = request.SessionId;
            }

            await publisher.PublishAsync(new HistoryRecord(pending.SessionId, pending.Day, pending.Subject, pending.Asked), token);

            previous = pending;
            pending = null;
            lastDay = request.Day;

            return previous;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<DayObservation> ReadYesterdayAsync(Guid sessionId, int day, CancellationToken token)
    {
        if (day == 1)
        {
            return DayObservation.Empty;
        }

        var asked = new bool[Semester.SubjectCount];
        if (rule.Kind == RuleKind.Random)
        {
            return new DayObservation(asked);
        }

        asked[(int)rule.A] = await ReadQuestionAsync(sessionId, day - 1, rule.A, token);
        if (rule.Kind == RuleKind.Xor)
        {
            asked[(int)rule.B] = await ReadQuestionAsync(sessionId, day - 1, rule.B, token);
        }

        return new DayObservation(asked);
    }

    private async Task<bool> ReadQuestionAsync(Guid sessionId, int day, Subject source, CancellationToken token)
    {
        using var response = await history.GetAsync($"api/history/{sessionId}/{day}/{(int)source}", token);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new InvalidOperationException($"В истории нет результата за день {day} по предмету {source}.");
        }

        response.EnsureSuccessStatusCode();

        var record = await response.Content.ReadFromJsonAsync<HistoryRecord>(cancellationToken: token);
        if (record is null || record.SessionId != sessionId || record.Day != day || record.Subject != source)
        {
            throw new InvalidOperationException("Сервис истории вернул неверный результат.");
        }

        return record.Asked;
    }
}

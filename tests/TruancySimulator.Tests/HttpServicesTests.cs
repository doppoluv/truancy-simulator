using System.Net;
using System.Net.Http.Json;
using TruancySimulator.History;
using TruancySimulator.Http;
using TruancySimulator.Student;
using TruancySimulator.Teacher;
using TruancySimulator.Tests.TestDoubles;

namespace TruancySimulator.Tests;

public sealed class HttpServicesTests
{
    [Fact]
    public void HistoryStore_DuplicateResultIsIdempotentButConflictingResultIsRejected()
    {
        var store = new HistoryStore();
        var record = new HistoryRecord(3, Subject.Physics, true);

        Assert.True(store.TryAdd(record));
        Assert.True(store.TryAdd(record));
        Assert.False(store.TryAdd(record with { Asked = false }));
        Assert.True(store.TryGet(3, Subject.Physics, out var saved));
        Assert.Equal(record, saved);
        Assert.False(store.TryGet(2, Subject.Physics, out _));
    }

    [Fact]
    public async Task TeacherService_UsesHistoryFromPreviousDayAndPostsOneResultPerDay()
    {
        var records = new Dictionary<(int, Subject), bool> { [(1, Subject.MathematicalAnalysis)] = true };
        var posts = 0;
        var reads = 0;

        using var http = new HttpClient(new StubHandler(async request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                reads++;
                Assert.Equal("api/history/1/0", request.RequestUri!.PathAndQuery.TrimStart('/'));
                return Json(new HistoryRecord(1, Subject.MathematicalAnalysis, true));
            }

            var record = await request.Content!.ReadFromJsonAsync<HistoryRecord>();
            Assert.NotNull(record);

            posts++;
            records[(record.Day, record.Subject)] = record.Asked;

            return Json(record);
        })) { BaseAddress = new Uri("http://localhost:5100/") };

        var teacher = new TeacherService(Subject.Physics,
            new TeacherRule(RuleKind.Copy, Subject.MathematicalAnalysis),
            new SequenceRandomSource(), http);

        Assert.False((await teacher.AskAsync(new QuestionRequest(1, true), default))!.Asked);
        Assert.True((await teacher.AskAsync(new QuestionRequest(2, false), default))!.Asked);
        Assert.True((await teacher.AskAsync(new QuestionRequest(2, false), default))!.Asked);
        Assert.Null(await teacher.AskAsync(new QuestionRequest(4, true), default));
        Assert.Equal(2, posts);
        Assert.Equal(1, reads);
        Assert.False(records[(1, Subject.Physics)]);
        Assert.True(records[(2, Subject.Physics)]);
    }

    [Fact]
    public async Task TeacherService_MissingPreviousResultDoesNotAssumeFalse()
    {
        using var http = new HttpClient(new StubHandler(request => Task.FromResult(
            request.Method == HttpMethod.Get ? new HttpResponseMessage(HttpStatusCode.NotFound) : Json(new HistoryRecord(1, Subject.Physics, false)))))
            { BaseAddress = new Uri("http://localhost:5100/") };

        var teacher = new TeacherService(Subject.Physics,
            new TeacherRule(RuleKind.Copy, Subject.MathematicalAnalysis),
            new SequenceRandomSource(), http);

        await teacher.AskAsync(new QuestionRequest(1, true), default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => teacher.AskAsync(new QuestionRequest(2, true), default));
    }

    [Fact]
    public async Task StudentClient_ExpulsionClearsScoreAndStopsFurtherHttpCalls()
    {
        var requests = new List<(int Day, Subject Subject, bool Attends)>();

        using var http = new HttpClient(new StubHandler(async request =>
        {
            var question = await request.Content!.ReadFromJsonAsync<QuestionRequest>();
            Assert.NotNull(question);

            var subject = (Subject)(request.RequestUri!.Port - 5101);
            requests.Add((question.Day, subject, question.Attends));

            return Json(new QuestionResponse(question.Day, subject, question.Day == 2 && subject == Subject.LinearAlgebra));
        }));

        var strategy = new RecordingStrategy(false);
        var student = new StudentClient(http, strategy);

        await student.AdvanceDayAsync();
        var result = await student.AdvanceDayAsync();
        var after = await student.AdvanceDayAsync();

        Assert.Equal(new SimulationState(0, 2, true), result);
        Assert.Same(result, after);
        Assert.Equal(8, requests.Count);
        Assert.All(requests, request => Assert.False(request.Attends));
        Assert.Equal(12, strategy.Decisions.Count);
        Assert.Single(strategy.Observations);
    }

    [Fact]
    public async Task StudentClient_ContinuesAfterHundredthDay()
    {
        var calls = 0;
        using var http = new HttpClient(new StubHandler(async request =>
        {
            var question = await request.Content!.ReadFromJsonAsync<QuestionRequest>();
            Assert.NotNull(question);
            calls++;
            return Json(new QuestionResponse(question.Day,
                (Subject)(request.RequestUri!.Port - 5101), false));
        }));
        var strategy = new RecordingStrategy(true);
        var student = new StudentClient(http, strategy);

        for (var day = 1; day <= 101; day++)
        {
            await student.AdvanceDayAsync();
        }

        Assert.Equal(new SimulationState(101, 101, false), student.State);
        Assert.Equal(606, calls);
        Assert.Equal(101, strategy.Observations.Count);
    }

    private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK){ Content = JsonContent.Create(value) };

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }
}

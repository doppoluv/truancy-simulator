using System.Net;
using System.Net.Http.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TruancySimulator.History;
using TruancySimulator.Http;
using TruancySimulator.Student;
using TruancySimulator.Teacher;
using TruancySimulator.Tests.TestDoubles;

namespace TruancySimulator.Tests;

public sealed class HttpServicesTests
{
    [Fact]
    public async Task HistoryStore_SeparatesSessionsAndDetectsCompleteDay()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        using var services = new ServiceCollection()
            .AddDbContextFactory<HistoryDbContext>(options => options.UseSqlite(connection))
            .BuildServiceProvider();
        var contexts = services.GetRequiredService<IDbContextFactory<HistoryDbContext>>();
        await using (var db = await contexts.CreateDbContextAsync())
        {
            await db.Database.EnsureCreatedAsync();
        }

        var store = new HistoryStore(contexts);
        var session = Guid.NewGuid();
        var otherSession = Guid.NewGuid();
        var record = new HistoryRecord(session, 3, Subject.Physics, true);

        Assert.True(await store.TryAddAsync(record));
        Assert.True(await store.TryAddAsync(record));
        Assert.False(await store.TryAddAsync(record with { Asked = false }));
        var saved = await store.TryGetAsync(session, 3, Subject.Physics);
        Assert.Equal(record, saved);
        Assert.Null(await store.TryGetAsync(otherSession, 3, Subject.Physics));
        Assert.False(await store.IsDayCompleteAsync(session, 3));

        foreach (var subject in Enum.GetValues<Subject>())
        {
            Assert.True(await store.TryAddAsync(new HistoryRecord(otherSession, 3, subject, false)));
            if (subject != Subject.Physics)
            {
                Assert.True(await store.TryAddAsync(new HistoryRecord(session, 3, subject, false)));
            }
        }

        var reopenedStore = new HistoryStore(contexts);
        Assert.Equal(record, await reopenedStore.TryGetAsync(session, 3, Subject.Physics));
        Assert.True(await reopenedStore.IsDayCompleteAsync(session, 3));
        Assert.True(await reopenedStore.IsDayCompleteAsync(otherSession, 3));
    }

    [Fact]
    public async Task TeacherService_UsesHistoryFromPreviousDayAndPublishesOneResultPerDay()
    {
        var session = Guid.NewGuid();
        var reads = 0;
        var publisher = new RecordingPublisher();
        using var http = new HttpClient(new StubHandler(request =>
        {
            reads++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"api/history/{session}/1/0", request.RequestUri!.PathAndQuery.TrimStart('/'));
            return Task.FromResult(Json(new HistoryRecord(session, 1, Subject.MathematicalAnalysis, true)));
        })) { BaseAddress = new Uri("http://localhost:5100/") };

        var teacher = new TeacherService(Subject.Physics,
            new TeacherRule(RuleKind.Copy, Subject.MathematicalAnalysis),
            new SequenceRandomSource(), http, publisher);

        Assert.False((await teacher.AskAsync(new QuestionRequest(session, 1, true), default))!.Asked);
        Assert.True((await teacher.AskAsync(new QuestionRequest(session, 2, false), default))!.Asked);
        Assert.True((await teacher.AskAsync(new QuestionRequest(session, 2, false), default))!.Asked);
        Assert.Null(await teacher.AskAsync(new QuestionRequest(session, 4, true), default));
        Assert.Null(await teacher.AskAsync(new QuestionRequest(Guid.NewGuid(), 3, true), default));
        Assert.Equal(2, publisher.Records.Count);
        Assert.Equal(1, reads);
        Assert.False(publisher.Records[0].Asked);
        Assert.True(publisher.Records[1].Asked);
    }

    [Fact]
    public async Task TeacherService_MissingPreviousResultDoesNotAssumeFalse()
    {
        var session = Guid.NewGuid();
        var publisher = new RecordingPublisher();
        using var http = new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound))))
            { BaseAddress = new Uri("http://localhost:5100/") };

        var teacher = new TeacherService(Subject.Physics,
            new TeacherRule(RuleKind.Copy, Subject.MathematicalAnalysis),
            new SequenceRandomSource(), http, publisher);

        await teacher.AskAsync(new QuestionRequest(session, 1, true), default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => teacher.AskAsync(new QuestionRequest(session, 2, true), default));
        Assert.Single(publisher.Records);
    }

    [Fact]
    public async Task StudentClient_ExpulsionClearsScoreAndStopsFurtherHttpCalls()
    {
        var requests = new List<(int Day, Subject Subject, bool Attends)>();

        using var http = new HttpClient(new StubHandler(async request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            var question = await request.Content!.ReadFromJsonAsync<QuestionRequest>();
            Assert.NotNull(question);

            var subject = (Subject)(request.RequestUri!.Port - 5101);
            requests.Add((question.Day, subject, question.Attends));

            return Json(new QuestionResponse(question.SessionId, question.Day, subject, question.Day == 2 && subject == Subject.LinearAlgebra));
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
            if (request.Method == HttpMethod.Get)
            {
                return new HttpResponseMessage(HttpStatusCode.OK);
            }

            var question = await request.Content!.ReadFromJsonAsync<QuestionRequest>();
            Assert.NotNull(question);
            calls++;
            return Json(new QuestionResponse(question.SessionId, question.Day, (Subject)(request.RequestUri!.Port - 5101), false));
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

    [Fact]
    public async Task StudentClient_WaitsForHistoryBeforeCommittingDay()
    {
        var completion = new TaskCompletionSource<HttpResponseMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        var historyRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var http = new HttpClient(new StubHandler(async request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                historyRequested.SetResult();
                return await completion.Task;
            }

            var question = await request.Content!.ReadFromJsonAsync<QuestionRequest>();
            Assert.NotNull(question);
            return Json(new QuestionResponse(question.SessionId, question.Day, (Subject)(request.RequestUri!.Port - 5101), false));
        }));
        var strategy = new RecordingStrategy(true);
        var student = new StudentClient(http, strategy);

        var advance = student.AdvanceDayAsync();
        await historyRequested.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(new SimulationState(0, 0, false), student.State);
        Assert.Empty(strategy.Observations);

        completion.SetResult(new HttpResponseMessage(HttpStatusCode.OK));
        Assert.Equal(new SimulationState(1, 1, false), await advance);
        Assert.Single(strategy.Observations);
    }

    private static HttpResponseMessage Json<T>(T value) => new(HttpStatusCode.OK) { Content = JsonContent.Create(value) };

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }

    private sealed class RecordingPublisher : IHistoryPublisher
    {
        public List<HistoryRecord> Records { get; } = [];

        public Task PublishAsync(HistoryRecord record, CancellationToken token)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }
    }
}

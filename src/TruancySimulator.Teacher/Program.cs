using TruancySimulator;
using TruancySimulator.Http;
using TruancySimulator.Teacher;

if (args.Length is < 3 or > 4 || !int.TryParse(args[0], out var subjectNumber)
    || !Enum.IsDefined((Subject)subjectNumber)
    || !Uri.TryCreate(args[1], UriKind.Absolute, out var historyUrl)
    || !Uri.TryCreate(args[2], UriKind.Absolute, out var listenUrl)
    || args.Length == 4 && !string.IsNullOrWhiteSpace(args[3]) && !int.TryParse(args[3], out _))
{
    Console.Error.WriteLine("Использование: TruancySimulator.Teacher <предмет 0..5> <URL истории> <URL сервиса> [seed]");
    return 1;
}

var subject = (Subject)subjectNumber;
var seed = args.Length == 4 && !string.IsNullOrWhiteSpace(args[3]) ? int.Parse(args[3]) : Random.Shared.Next();
var random = new RandomSource(unchecked(seed + subjectNumber));
var rule = TeacherRule.Generate(random);

await using var publisher = new RabbitMqHistoryPublisher();
await publisher.InitializeAsync();

var builder = WebApplication.CreateBuilder();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddSingleton<IHistoryPublisher>(publisher);
builder.Services.AddSingleton(new TeacherService(subject, rule, random,
    new HttpClient { BaseAddress = historyUrl, Timeout = TimeSpan.FromSeconds(10) }, publisher));

var app = builder.Build();
app.Urls.Add(listenUrl.ToString());

app.MapGet("/health", () => Results.Ok());
app.MapGet("/ready", async (TeacherService teacher, CancellationToken token) =>
    await teacher.IsReadyAsync(token) ? Results.Ok() : Results.StatusCode(503));
app.MapPost("/api/questions", async (QuestionRequest request, TeacherService teacher, CancellationToken token) =>
{
    if (request.SessionId == Guid.Empty || request.Day < 1)
    {
        return Results.BadRequest();
    }

    try
    {
        var result = await teacher.AskAsync(request, token);
        return result is null ? Results.Conflict("Дни нужно обрабатывать последовательно.") : Results.Ok(result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(ex.Message);
    }
    catch (HttpRequestException ex)
    {
        return Results.Problem($"Сервис истории недоступен: {ex.Message}", statusCode: 503);
    }
    catch (TaskCanceledException)
    {
        return Results.Problem("Сервис истории не ответил вовремя.", statusCode: 503);
    }
});

await app.RunAsync();

return 0;

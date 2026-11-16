using TruancySimulator;
using TruancySimulator.History;
using TruancySimulator.Http;

if (args.Length > 1)
{
    Console.Error.WriteLine("Использование: TruancySimulator.History [URL], например http://localhost:5100");
    return 1;
}

var builder = WebApplication.CreateBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddSingleton<HistoryStore>();

var app = builder.Build();
app.Urls.Add(args.Length == 0 ? "http://localhost:5100" : args[0]);

app.MapGet("/health", () => Results.Ok());
app.MapGet("/api/history/{day:int}/{subject:int}", (int day, int subject, HistoryStore store) =>
{
    if (day < 1 || !Enum.IsDefined((Subject)subject))
    {
        return Results.BadRequest();
    }

    return store.TryGet(day, (Subject)subject, out var record) ? Results.Ok(record) : Results.NotFound();
});
app.MapPost("/api/history", (HistoryRecord record, HistoryStore store) =>
{
    if (record.Day < 1 || !Enum.IsDefined(record.Subject))
    {
        return Results.BadRequest();
    }

    return store.TryAdd(record) ? Results.Ok(record) : Results.Conflict();
});

await app.RunAsync();

return 0;

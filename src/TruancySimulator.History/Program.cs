using Microsoft.EntityFrameworkCore;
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
var connectionString = Environment.GetEnvironmentVariable("TRUANCY_HISTORY_DB")
    ?? throw new InvalidOperationException("Задайте TRUANCY_HISTORY_DB для подключения к PostgreSQL.");
builder.Services.AddDbContextFactory<HistoryDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddSingleton<HistoryStore>();
builder.Services.AddSingleton<HistoryConsumer>();
builder.Services.AddHostedService(provider => provider.GetRequiredService<HistoryConsumer>());

var app = builder.Build();
app.Urls.Add(args.Length == 0 ? "http://localhost:5100" : args[0]);

await using (var db = await app.Services.GetRequiredService<IDbContextFactory<HistoryDbContext>>().CreateDbContextAsync())
{
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/health", async (HistoryConsumer consumer,
    IDbContextFactory<HistoryDbContext> contexts, CancellationToken token) =>
{
    if (!consumer.IsReady)
    {
        return Results.StatusCode(503);
    }

    await using var db = await contexts.CreateDbContextAsync(token);
    return await db.Database.CanConnectAsync(token) ? Results.Ok() : Results.StatusCode(503);
});
app.MapGet("/api/history/{sessionId:guid}/{day:int}/{subject:int}",
    async (Guid sessionId, int day, int subject, HistoryStore store, CancellationToken token) =>
{
    if (sessionId == Guid.Empty || day < 1 || !Enum.IsDefined((Subject)subject))
    {
        return Results.BadRequest();
    }

    var record = await store.TryGetAsync(sessionId, day, (Subject)subject, token);
    return record is null ? Results.NotFound() : Results.Ok(record);
});
app.MapGet("/api/history/days/{sessionId:guid}/{day:int}/complete",
    async (Guid sessionId, int day, HistoryStore store, CancellationToken token) =>
{
    if (sessionId == Guid.Empty || day < 1)
    {
        return Results.BadRequest();
    }

    return await store.IsDayCompleteAsync(sessionId, day, token) ? Results.Ok() : Results.Accepted();
});

await app.RunAsync();

return 0;

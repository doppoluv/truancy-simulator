using Npgsql;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TruancySimulator.Hosting;
using TruancySimulator;
using TruancySimulator.Postgres;

Guid id = default;
int seed = Random.Shared.Next();

bool create = args is ["new"] || (args is ["new", var seedText] && int.TryParse(seedText, out seed));
bool resume = args is ["resume", var idText] && Guid.TryParse(idText, out id);
if (!create && !resume)
{
    Console.Error.WriteLine("Используйте new <seed> или resume <ID семестра>.");
    return 1;
}

try
{
    var connection = DatabaseConfiguration.LoadConnectionString();
    await using var db = NpgsqlDataSource.Create(connection);
    var store = new SemesterStore(db);
    await store.InitializeAsync();

    var session = create ? await store.CreateAsync(seed) : await store.ResumeAsync(id);
    var simulator = session.Simulator;

    var builder = Host.CreateApplicationBuilder();
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    builder.Services.AddSingleton(simulator);
    builder.Services.AddSingleton<Func<SimulationState, Task>>(state => store.SaveDayAsync(session.Id, state));
    builder.Services.AddSimulationWorkers(new SimulationOptions(TimeSpan.FromSeconds(ServiceRegistration.DayInterval), Semester.Days));

    using var host = builder.Build();
    var reporter = host.Services.GetRequiredService<ConsoleReporter>();
    Console.WriteLine($"ID: {session.Id} | Сохранено дней: {simulator.State.DaysStarted}");
    reporter.WriteStart(session.Seed, !Console.IsInputRedirected);
    await host.RunAsync();

    if (Environment.ExitCode == 0) {
        reporter.WriteFinal(simulator.State);
    }
}
catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
{
    Console.Error.WriteLine("Этот день уже сохранён другим запуском.");
    return 1;
}
catch (Exception ex) when (ex is NpgsqlException or InvalidOperationException or ArgumentException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

return Environment.ExitCode;

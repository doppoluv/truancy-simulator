using Microsoft.Extensions.Hosting;

namespace TruancySimulator.Hosting;

public sealed class SimulationWorker(
    DaySimulator simulator,
    SimulationOptions options,
    ConsoleReporter reporter,
    IHostApplicationLifetime lifetime,
    Func<SimulationState, Task>? saveDay = null) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, lifetime.ApplicationStopping);
        var token = cancellation.Token;

        try
        {
            using var timer = new PeriodicTimer(options.DayInterval);
            while (await timer.WaitForNextTickAsync(token))
            {
                token.ThrowIfCancellationRequested();
                var state = simulator.AdvanceDay();

                if (saveDay is not null) {
                    await saveDay(state);
                }

                reporter.WriteDay(state);
                if (state.Expelled || state.DaysStarted == options.LastDay)
                {
                    lifetime.StopApplication();
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch
        {
            Environment.ExitCode = 1;
            throw;
        }
    }
}

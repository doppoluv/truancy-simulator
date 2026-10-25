using Microsoft.Extensions.Hosting;

namespace TruancySimulator.Hosting;

public sealed class SimulationWorker(
    DaySimulator simulator,
    SimulationOptions options,
    ConsoleReporter reporter,
    IHostApplicationLifetime lifetime) : BackgroundService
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
                reporter.WriteDay(state);
                if (state.Expelled)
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

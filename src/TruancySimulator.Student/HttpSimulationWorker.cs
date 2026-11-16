using Microsoft.Extensions.Hosting;
using TruancySimulator.Hosting;

namespace TruancySimulator.Student;

public sealed class HttpSimulationWorker(
    StudentClient student,
    SimulationOptions options,
    ConsoleReporter reporter,
    IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await student.WaitForTeachersAsync(stoppingToken);
            using var timer = new PeriodicTimer(options.DayInterval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                var state = await student.AdvanceDayAsync(stoppingToken);
                reporter.WriteDay(state);

                if (state.Expelled)
                {
                    lifetime.StopApplication();
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch
        {
            Environment.ExitCode = 1;
            throw;
        }
    }
}

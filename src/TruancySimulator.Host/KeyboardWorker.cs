using Microsoft.Extensions.Hosting;

namespace TruancySimulator.Hosting;

public sealed class KeyboardWorker(IKeyboardInput input, IHostApplicationLifetime lifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!input.IsAvailable)
        {
            return;
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, lifetime.ApplicationStopping);
        var token = cancellation.Token;

        try
        {
            while (!token.IsCancellationRequested)
            {
                if (input.ReadKeyIfAvailable() is ConsoleKey.Q or ConsoleKey.Escape)
                {
                    lifetime.StopApplication();
                    return;
                }

                await Task.Delay(100, token);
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

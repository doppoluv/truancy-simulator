using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TruancySimulator;
using TruancySimulator.Hosting;

Console.OutputEncoding = Encoding.UTF8;

var seed = Random.Shared.Next();

var builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole();
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.AddSimulation(seed);

using var host = builder.Build();
var reporter = host.Services.GetRequiredService<ConsoleReporter>();
var simulator = host.Services.GetRequiredService<DaySimulator>();
reporter.WriteStart(seed, !Console.IsInputRedirected);
await host.RunAsync();

if (Environment.ExitCode == 0) {
    reporter.WriteFinal(simulator.State);
} else {
    Console.Error.WriteLine("Программа остановлена из-за ошибки фоновой службы.");
}

return Environment.ExitCode;

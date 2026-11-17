using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TruancySimulator;
using TruancySimulator.Hosting;
using TruancySimulator.Student;

Console.OutputEncoding = Encoding.UTF8;

var firstPort = 5101;
if (args.Length > 1 || args.Length == 1 && (!int.TryParse(args[0], out firstPort) || firstPort is < 1 or > 65530))
{
    Console.Error.WriteLine("Использование: TruancySimulator.Student [порт первого преподавателя]");
    return 1;
}

try
{
    IReadOnlyList<Uri>? teacherUrls = null;
    var template = Environment.GetEnvironmentVariable("TRUANCY_TEACHER_URL_TEMPLATE");
    if (!string.IsNullOrWhiteSpace(template))
    {
        if (!template.Contains("{subject}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("TRUANCY_TEACHER_URL_TEMPLATE должен содержать {subject}.");
        }

        teacherUrls = Enum.GetValues<Subject>().Select(subject =>
        {
            var url = template.Replace("{subject}", ((int)subject).ToString(), StringComparison.Ordinal);
            return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttp
                ? uri : throw new InvalidOperationException($"Неверный URL преподавателя: {url}");
        }).ToArray();
    }

    var historyAddress = Environment.GetEnvironmentVariable("TRUANCY_HISTORY_URL") ?? "http://localhost:5100/";
    if (!Uri.TryCreate(historyAddress, UriKind.Absolute, out var historyUrl)
        || historyUrl.Scheme != Uri.UriSchemeHttp)
    {
        throw new InvalidOperationException("TRUANCY_HISTORY_URL должен быть HTTP URL.");
    }

    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    var student = new StudentClient(http, new StudentStrategy(), firstPort, teacherUrls, historyUrl);
    var intervalText = Environment.GetEnvironmentVariable("TRUANCY_DAY_INTERVAL_MS");
    var intervalMs = 5000;
    if (!string.IsNullOrWhiteSpace(intervalText) && (!int.TryParse(intervalText, out intervalMs) || intervalMs < 1))
    {
        throw new InvalidOperationException("TRUANCY_DAY_INTERVAL_MS должен быть положительным числом.");
    }

    var options = new SimulationOptions(TimeSpan.FromMilliseconds(intervalMs));
    var builder = Host.CreateApplicationBuilder();
    builder.Logging.SetMinimumLevel(LogLevel.Warning);
    builder.Services.AddSingleton(student);
    builder.Services.AddSimulationWorkers<HttpSimulationWorker>(options);

    using var host = builder.Build();
    var reporter = host.Services.GetRequiredService<ConsoleReporter>();
    reporter.WriteStart(!Console.IsInputRedirected);
    await host.RunAsync();

    if (Environment.ExitCode == 0)
    {
        reporter.WriteFinal(student.State);
    }

    return Environment.ExitCode;
}
catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or TaskCanceledException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

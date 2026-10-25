using Microsoft.Extensions.DependencyInjection;

namespace TruancySimulator.Hosting;

public static class ServiceRegistration
{
    private const double DayInterval = 0.5;

    public static IServiceCollection AddSimulation(this IServiceCollection services, int seed)
    {
        services.AddSingleton<IRandomSource>(new RandomSource(seed));
        services.AddSingleton<TeacherRuleFactory>();
        services.AddSingleton<IStudentStrategy, StudentStrategy>();
        services.AddSingleton(provider => new DaySimulator(
            provider.GetRequiredService<TeacherRuleFactory>().CreateRules(),
            provider.GetRequiredService<IRandomSource>(),
            provider.GetRequiredService<IStudentStrategy>()));
        services.AddSingleton(new SimulationOptions(TimeSpan.FromSeconds(DayInterval)));
        services.AddSingleton<TextWriter>(TextWriter.Synchronized(Console.Out));
        services.AddSingleton<ConsoleReporter>();
        services.AddSingleton<IKeyboardInput, ConsoleKeyboardInput>();
        services.AddHostedService<SimulationWorker>();
        services.AddHostedService<KeyboardWorker>();

        return services;
    }
}

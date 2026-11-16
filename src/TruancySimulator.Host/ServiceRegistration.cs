using Microsoft.Extensions.DependencyInjection;

namespace TruancySimulator.Hosting;

public static class ServiceRegistration
{
    public static double DayInterval = 0.5;

    public static IServiceCollection AddSimulation(this IServiceCollection services, int seed)
    {
        services.AddSingleton<IRandomSource>(new RandomSource(seed));
        services.AddSingleton<TeacherRuleFactory>();
        services.AddSingleton<IStudentStrategy, StudentStrategy>();
        services.AddSingleton(provider => new DaySimulator(
            provider.GetRequiredService<TeacherRuleFactory>().CreateRules(),
            provider.GetRequiredService<IRandomSource>(),
            provider.GetRequiredService<IStudentStrategy>()));

        return services.AddSimulationWorkers(new SimulationOptions(TimeSpan.FromSeconds(DayInterval)));
    }

    public static IServiceCollection AddSimulationWorkers(this IServiceCollection services, SimulationOptions options)
        => services.AddSimulationWorkers<SimulationWorker>(options);

    public static IServiceCollection AddSimulationWorkers<TWorker>(this IServiceCollection services, SimulationOptions options)
        where TWorker : class, Microsoft.Extensions.Hosting.IHostedService
    {
        services.AddSingleton(options);
        services.AddSingleton<TextWriter>(TextWriter.Synchronized(Console.Out));
        services.AddSingleton<ConsoleReporter>();
        services.AddSingleton<IKeyboardInput, ConsoleKeyboardInput>();
        services.AddHostedService<TWorker>();
        services.AddHostedService<KeyboardWorker>();

        return services;
    }
}

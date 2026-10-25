namespace TruancySimulator.Hosting;

public interface IKeyboardInput
{
    bool IsAvailable { get; }
    ConsoleKey? ReadKeyIfAvailable();
}

public sealed class ConsoleKeyboardInput : IKeyboardInput
{
    public bool IsAvailable => !Console.IsInputRedirected;

    public ConsoleKey? ReadKeyIfAvailable() => Console.KeyAvailable ? Console.ReadKey(intercept: true).Key : null;
}

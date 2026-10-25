namespace TruancySimulator.Hosting;

public interface IKeyboardInput
{
    bool IsAvailable {get; }
    ConsoleKey? ReadKeyIfAvailable();
}
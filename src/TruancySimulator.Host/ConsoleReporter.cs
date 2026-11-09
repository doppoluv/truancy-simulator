namespace TruancySimulator.Hosting;

public sealed class ConsoleReporter(TextWriter output, SimulationOptions options)
{
    public void WriteStart(int seed, bool keyboardAvailable)
    {
        output.WriteLine($"Интервал между днями: {options.DayInterval.TotalSeconds} с.");
        output.WriteLine(keyboardAvailable ? "Для остановки нажмите Q, Esc или Ctrl+C." : "Остановка - Ctrl+C.");
    }

    public void WriteDay(SimulationState state) => output.WriteLine(
        $"День: {state.DaysStarted} | Общее удовольствие: {state.Pleasure} | Среднее в день: {state.AveragePleasure:F2}");

    public void WriteFinal(SimulationState state)
    {
        output.WriteLine(state.Expelled
            ? $"Студент отчислен на дне {state.DaysStarted}. Всё удовольствие обнулено."
            : state.DaysStarted == options.LastDay ? "Семестр завершён." : "Программа остановлена.");
    }
}

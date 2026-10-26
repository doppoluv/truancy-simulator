using System.Text;
using TruancySimulator;

Console.OutputEncoding = Encoding.UTF8;

var seed = Random.Shared.Next();

var random = new RandomSource(seed);
var teachers = Enumerable.Range(0, Semester.SubjectCount).Select(_ => TeacherRule.Generate(random)).ToArray();
var simulator = new SemesterSimulator(teachers, random);
var result = simulator.Run(new StudentStrategy());

Console.WriteLine(result.Expelled ? "Статус: студент отчислен." : "Статус: семестр завершён.");
Console.WriteLine($"Начато учебных дней: {result.DaysStarted}");

if (result.Expelled)
{
    Console.WriteLine($"День отчисления: {result.ExpulsionDay}");
}

Console.WriteLine($"Общее удовольствие за семестр: {result.Pleasure}");
Console.WriteLine($"Среднее удовольствие в день: {result.AveragePleasure:F2}");

return 0;
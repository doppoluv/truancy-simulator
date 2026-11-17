namespace TruancySimulator.Http;

public sealed record HistoryRecord(Guid SessionId, int Day, Subject Subject, bool Asked);

public sealed record QuestionRequest(Guid SessionId, int Day, bool Attends);

public sealed record QuestionResponse(Guid SessionId, int Day, Subject Subject, bool Asked);

public static class HistoryQueue
{
    public const string Name = "truancy.history";
}

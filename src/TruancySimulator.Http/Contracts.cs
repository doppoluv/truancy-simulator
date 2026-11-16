namespace TruancySimulator.Http;

public sealed record HistoryRecord(int Day, Subject Subject, bool Asked);

public sealed record QuestionRequest(int Day, bool Attends);

public sealed record QuestionResponse(int Day, Subject Subject, bool Asked);

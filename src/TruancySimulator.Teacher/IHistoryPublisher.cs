using TruancySimulator.Http;

namespace TruancySimulator.Teacher;

public interface IHistoryPublisher
{
    Task PublishAsync(HistoryRecord record, CancellationToken token);
}

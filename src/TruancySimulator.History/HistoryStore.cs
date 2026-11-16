using System.Collections.Concurrent;
using TruancySimulator.Http;

namespace TruancySimulator.History;

public sealed class HistoryStore
{
    private readonly ConcurrentDictionary<(int Day, Subject Subject), bool> records = new();

    public bool TryGet(int day, Subject subject, out HistoryRecord record)
    {
        if (records.TryGetValue((day, subject), out var asked))
        {
            record = new HistoryRecord(day, subject, asked);
            return true;
        }

        record = default!;
        return false;
    }

    public bool TryAdd(HistoryRecord record)
    {
        var key = (record.Day, record.Subject);
        return records.TryAdd(key, record.Asked) || records.TryGetValue(key, out var existing) && existing == record.Asked;
    }
}

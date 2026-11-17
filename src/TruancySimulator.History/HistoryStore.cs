using Microsoft.EntityFrameworkCore;
using Npgsql;
using TruancySimulator.Http;

namespace TruancySimulator.History;

public sealed class HistoryStore(IDbContextFactory<HistoryDbContext> contexts)
{
    public async Task<HistoryRecord?> TryGetAsync(Guid sessionId, int day, Subject subject,
        CancellationToken token = default)
    {
        await using var db = await contexts.CreateDbContextAsync(token);
        var asked = await db.Records.AsNoTracking()
            .Where(record => record.SessionId == sessionId && record.Day == day && record.Subject == subject)
            .Select(record => (bool?)record.Asked)
            .SingleOrDefaultAsync(token);

        return asked is null ? null : new HistoryRecord(sessionId, day, subject, asked.Value);
    }

    public async Task<bool> TryAddAsync(HistoryRecord record, CancellationToken token = default)
    {
        await using var db = await contexts.CreateDbContextAsync(token);
        var existing = await db.Records.AsNoTracking().SingleOrDefaultAsync(entry =>
            entry.SessionId == record.SessionId && entry.Day == record.Day
            && entry.Subject == record.Subject, token);
        if (existing is not null)
        {
            return existing.Asked == record.Asked;
        }

        db.Records.Add(new HistoryEntry
        {
            SessionId = record.SessionId,
            Day = record.Day,
            Subject = record.Subject,
            Asked = record.Asked
        });

        try
        {
            await db.SaveChangesAsync(token);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            var saved = await TryGetAsync(record.SessionId, record.Day, record.Subject, token);
            return saved?.Asked == record.Asked;
        }
    }

    public async Task<bool> IsDayCompleteAsync(Guid sessionId, int day, CancellationToken token = default)
    {
        await using var db = await contexts.CreateDbContextAsync(token);
        var count = await db.Records.AsNoTracking().CountAsync(record => record.SessionId == sessionId && record.Day == day, token);
        return count == Semester.SubjectCount;
    }
}

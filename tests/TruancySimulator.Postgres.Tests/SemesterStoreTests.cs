using Npgsql;
using Xunit;
using TruancySimulator.Postgres;

namespace TruancySimulator.Postgres.Tests;

public sealed class SemesterStoreTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(17)]
    public async Task ResumeAsync_AfterRestart_MatchesUninterruptedSemester(int pauseDay)
    {
        var connection = DatabaseConfiguration.LoadConnectionString("_TEST");
        var reference = new SemesterSession(Guid.NewGuid(), 23209);
        Guid id;

        await using (var db = NpgsqlDataSource.Create(connection))
        {
            var store = new SemesterStore(db);
            await store.InitializeAsync();
            var session = await store.CreateAsync(23209);
            id = session.Id;

            for (var i = 0; i < pauseDay; i++)
            {
                var state = session.Simulator.AdvanceDay();
                Assert.Equal(reference.Simulator.AdvanceDay(), state);
                await store.SaveDayAsync(id, state);
            }
        }

        await using var reopened = NpgsqlDataSource.Create(connection);
        var repository = new SemesterStore(reopened);
        var resumed = await repository.ResumeAsync(id);
        Assert.Equal(reference.Simulator.State, resumed.Simulator.State);
        Assert.Equal(reference.Rules.Select(r => (r.Kind, r.A, r.B)), resumed.Rules.Select(r => (r.Kind, r.A, r.B)));

        while (!reference.Simulator.State.Expelled && reference.Simulator.State.DaysStarted < Semester.Days)
        {
            var next = resumed.Simulator.AdvanceDay();
            Assert.Equal(reference.Simulator.AdvanceDay(), next);
            await repository.SaveDayAsync(id, next);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => repository.ResumeAsync(id));
    }
}

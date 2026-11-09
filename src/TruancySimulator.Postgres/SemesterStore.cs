using Npgsql;
using System.Text.Json;

namespace TruancySimulator.Postgres;

public sealed class SemesterStore(NpgsqlDataSource db)
{
    public async Task InitializeAsync()
    {
        await using var cmd = db.CreateCommand("""
            CREATE TABLE IF NOT EXISTS truancy_sessions (
                id uuid PRIMARY KEY, seed integer NOT NULL, rules jsonb NOT NULL);
            CREATE TABLE IF NOT EXISTS truancy_days (
                session_id uuid NOT NULL REFERENCES truancy_sessions(id),
                day integer NOT NULL CHECK (day BETWEEN 1 AND 100),
                pleasure integer NOT NULL, expelled boolean NOT NULL,
                PRIMARY KEY (session_id, day));
            """);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<SemesterSession> CreateAsync(int seed)
    {
        var session = new SemesterSession(Guid.NewGuid(), seed);

        await using var cmd = db.CreateCommand("""
            INSERT INTO truancy_sessions(id, seed, rules) VALUES ($1, $2, $3::jsonb)
            """);
        cmd.Parameters.AddWithValue(session.Id);
        cmd.Parameters.AddWithValue(seed);
        cmd.Parameters.AddWithValue(JsonSerializer.Serialize(session.Rules));
        await cmd.ExecuteNonQueryAsync();

        return session;
    }

    public async Task SaveDayAsync(Guid id, SimulationState state)
    {
        await using var cmd = db.CreateCommand("""
            INSERT INTO truancy_days(session_id, day, pleasure, expelled) VALUES ($1, $2, $3, $4)
            """);
        cmd.Parameters.AddWithValue(id);
        cmd.Parameters.AddWithValue(state.DaysStarted);
        cmd.Parameters.AddWithValue(state.Pleasure);
        cmd.Parameters.AddWithValue(state.Expelled);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<SemesterSession> ResumeAsync(Guid id)
    {
        await using var cmd = db.CreateCommand("""
            SELECT s.seed, s.rules::text, d.day, d.pleasure, d.expelled
            FROM truancy_sessions s LEFT JOIN truancy_days d ON d.session_id = s.id
            WHERE s.id = $1 ORDER BY d.day
            """);
        cmd.Parameters.AddWithValue(id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) {
            throw new InvalidOperationException("Семестр с таким ID не найден.");
        }

        var session = new SemesterSession(id, reader.GetInt32(0));
        var rules = JsonSerializer.Deserialize<TeacherRule[]>(reader.GetString(1));
        if (rules is null || !rules.Select(r => (r.Kind, r.A, r.B)).SequenceEqual(session.Rules.Select(r => (r.Kind, r.A, r.B)))) {
            throw new InvalidOperationException("Сохранённые правила не совпали при восстановлении.");
        }

        do
        {
            if (reader.IsDBNull(2)) {
                break;
            }

            var saved = new SimulationState(reader.GetInt32(3), reader.GetInt32(2), reader.GetBoolean(4));
            if (session.Simulator.AdvanceDay() != saved) {
                throw new InvalidOperationException("История семестра не совпала при восстановлении.");
            }
        } while (await reader.ReadAsync());

        var state = session.Simulator.State;
        if (state.Expelled || state.DaysStarted >= Semester.Days) {
            throw new InvalidOperationException($"Семестр уже завершён.\nСреднее в день: {state.AveragePleasure:F2}");
        }

        return session;
    }
}

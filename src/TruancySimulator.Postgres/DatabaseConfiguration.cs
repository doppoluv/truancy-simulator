using Npgsql;

namespace TruancySimulator.Postgres;

public static class DatabaseConfiguration
{
    public static string LoadConnectionString(string suffix = "")
    {
        if (suffix is not ("" or "_TEST"))
        {
            throw new ArgumentException("Неизвестный набор настроек БД.", nameof(suffix));
        }

        DotNetEnv.Env.NoClobber().TraversePath().Load();

        string Required(string name)
        {
            name += suffix;
            var value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Укажите {name} в .env или переменные окружения.");
            }

            return value;
        }

        var portText = Required("DB_PORT");
        if (!int.TryParse(portText, out var port) || port is < 1 or > 65535)
        {
            throw new InvalidOperationException("DB_PORT должен быть числом от 1 до 65535.");
        }

        return new NpgsqlConnectionStringBuilder
        {
            Host = Required("DB_HOST"),
            Port = port,
            Database = Required("DB_NAME"),
            Username = Required("DB_USER"),
            Password = Required("DB_PASSWORD")
        }.ConnectionString;
    }
}

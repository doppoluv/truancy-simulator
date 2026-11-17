using System.Text.Json;
using RabbitMQ.Client;
using TruancySimulator.Http;

namespace TruancySimulator.Teacher;

public sealed class RabbitMqHistoryPublisher : IHistoryPublisher, IAsyncDisposable
{
    private IConnection? connection;
    private IChannel? channel;

    public async Task InitializeAsync(CancellationToken token = default)
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest",
            AutomaticRecoveryEnabled = true
        };

        connection = await factory.CreateConnectionAsync(token);
        channel = await connection.CreateChannelAsync(new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true), token);

        await channel.QueueDeclareAsync(HistoryQueue.Name, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: token);
    }

    public async Task PublishAsync(HistoryRecord record, CancellationToken token)
    {
        if (channel is null)
        {
            throw new InvalidOperationException("Соединение с очередью не запущено.");
        }

        var body = JsonSerializer.SerializeToUtf8Bytes(record, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await channel.BasicPublishAsync(exchange: string.Empty,
            routingKey: HistoryQueue.Name, mandatory: true,
            basicProperties: properties, body: body, cancellationToken: token);
    }

    public async ValueTask DisposeAsync()
    {
        if (channel is not null)
        {
            await channel.DisposeAsync();
        }

        if (connection is not null)
        {
            await connection.DisposeAsync();
        }
    }
}

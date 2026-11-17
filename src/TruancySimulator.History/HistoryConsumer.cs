using System.Text.Json;
using Microsoft.Extensions.Hosting;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TruancySimulator.Http;

namespace TruancySimulator.History;

public sealed class HistoryConsumer(HistoryStore store, ILogger<HistoryConsumer> logger) : BackgroundService
{
    private volatile bool ready;

    public bool IsReady => ready;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST") ?? "localhost",
            UserName = Environment.GetEnvironmentVariable("RABBITMQ_USER") ?? "guest",
            Password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD") ?? "guest",
            AutomaticRecoveryEnabled = true
        };

        using var connection = await factory.CreateConnectionAsync(stoppingToken);
        using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);
        await channel.QueueDeclareAsync(HistoryQueue.Name, durable: true,
            exclusive: false, autoDelete: false, arguments: null, cancellationToken: stoppingToken);
        await channel.BasicQosAsync(0, 1, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            HistoryRecord? record;
            try
            {
                record = JsonSerializer.Deserialize<HistoryRecord>(delivery.Body.Span,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Неверное сообщение в очереди истории.");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }

            if (record is null || record.SessionId == Guid.Empty || record.Day < 1 || !Enum.IsDefined(record.Subject))
            {
                logger.LogError("Недопустимый результат в очереди истории.");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }

            bool saved;
            try
            {
                saved = await store.TryAddAsync(record, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Не удалось сохранить результат в PostgreSQL; сообщение будет доставлено снова.");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
                return;
            }

            if (!saved)
            {
                logger.LogError("Противоречивый результат в очереди истории.");
                await channel.BasicRejectAsync(delivery.DeliveryTag, requeue: false);
                return;
            }

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        };

        await channel.BasicConsumeAsync(HistoryQueue.Name, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);
        ready = true;

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            ready = false;
        }
    }
}

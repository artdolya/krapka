using System.Text.Json;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace KrapkaNet.Messaging.RabbitMq;

/// <summary>Manages a RabbitMQ connection, serializes confirmed JSON publications, and reconnects consumers.</summary>
/// <param name="options">Connection settings for the broker.</param>
/// <param name="declareTopology">Declares a named exchange and its required bindings before the first publication on each channel.</param>
/// <param name="logger">Receives subscription failure and malformed delivery diagnostics.</param>
public sealed class RabbitMqConnection(RabbitMqConnectionOptions options,
    Func<IChannel, string, CancellationToken, Task> declareTopology, ILogger logger) : IAsyncDisposable
{
    private readonly ConnectionFactory factory = new()
    {
        HostName = options.Host, Port = options.Port, VirtualHost = options.VirtualHost,
        UserName = options.Username, Password = options.Password,
        // Consumers reattach and publishers reopen on their next call.
        AutomaticRecoveryEnabled = false
    };
    private readonly SemaphoreSlim connectionLock = new(1);
    private readonly SemaphoreSlim publishLock = new(1);
    private readonly HashSet<string> declaredExchanges = new(StringComparer.Ordinal);
    private IConnection? connection;
    private IChannel? publisher;

    /// <summary>Identifies RabbitMQ and network errors an adapter can report as an unavailable transport.</summary>
    public static bool IsTransportFailure(Exception ex) =>
        ex is IOException or TimeoutException or RabbitMQClientException or System.Net.Sockets.SocketException;

    /// <summary>Opens a caller-owned channel, with publisher confirmations when requested.</summary>
    public async Task<IChannel> OpenChannelAsync(bool confirms, CancellationToken cancellationToken)
    {
        await connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (connection?.IsOpen != true)
            {
                if (connection is not null)
                    await connection.DisposeAsync();
                connection = await factory.CreateConnectionAsync(cancellationToken);
            }

            return await connection.CreateChannelAsync(
                new CreateChannelOptions(confirms, confirms), cancellationToken);
        }
        finally
        {
            connectionLock.Release();
        }
    }

    /// <summary>Publishes a JSON payload and waits for broker confirmation.</summary>
    public Task PublishAsync<T>(string exchange, string routingKey, bool mandatory,
        BasicProperties properties, T value, CancellationToken cancellationToken) =>
        PublishAsync(exchange, routingKey, mandatory, properties, value, ensureTopology: true, cancellationToken);

    /// <summary>Publishes with confirmation, optionally declaring the topology on the publisher channel.</summary>
    public async Task PublishAsync<T>(string exchange, string routingKey, bool mandatory,
        BasicProperties properties, T value, bool ensureTopology, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(value);
        await publishLock.WaitAsync(cancellationToken);
        try
        {
            if (publisher?.IsOpen != true)
            {
                if (publisher is not null)
                    await publisher.DisposeAsync();
                publisher = await OpenChannelAsync(true, cancellationToken);
                declaredExchanges.Clear();
            }

            if (ensureTopology && exchange.Length != 0 && !declaredExchanges.Contains(exchange))
            {
                await declareTopology(publisher, exchange, cancellationToken);
                declaredExchanges.Add(exchange);
            }

            properties.ContentType = "application/json";
            await publisher.BasicPublishAsync(exchange, routingKey, mandatory, properties, body, cancellationToken);
        }
        finally
        {
            publishLock.Release();
        }
    }

    /// <summary>Runs a subscription until cancellation, recreating the queue bindings after a disconnect.</summary>
    /// <remarks>Successful handlers are acknowledged. A deserializer that throws <see cref="JsonException"/>
    /// rejects the delivery without requeueing. Handler failures allow redelivery.</remarks>
    public async Task ConsumeAsync<T>(
        Func<IChannel, CancellationToken, Task<string>> prepareQueue,
        Func<string, T, IReadOnlyBasicProperties, CancellationToken, Task> deliver,
        Action<bool>? readiness,
        CancellationToken stoppingToken,
        Func<string, ReadOnlyMemory<byte>, T?>? deserialize = null) where T : class
    {
        deserialize ??= static (_, body) => JsonSerializer.Deserialize<T>(body.Span);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var channel = await OpenChannelAsync(false, stoppingToken);
                var queue = await prepareQueue(channel, stoppingToken);
                await channel.BasicQosAsync(0, 1, false, stoppingToken);

                var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.UnregisteredAsync += (_, _) => { stopped.TrySetResult(); return Task.CompletedTask; };
                channel.ChannelShutdownAsync += (_, _) => { stopped.TrySetResult(); return Task.CompletedTask; };
                consumer.ReceivedAsync += async (_, delivery) =>
                {
                    try
                    {
                        T message;
                        try
                        {
                            message = deserialize(delivery.RoutingKey, delivery.Body)
                                ?? throw new JsonException("Empty RabbitMQ payload.");
                        }
                        catch (JsonException ex)
                        {
                            logger.LogWarning(ex, "Rejected malformed JSON on RabbitMQ queue {Queue}.", queue);
                            await channel.BasicRejectAsync(delivery.DeliveryTag, false, stoppingToken);
                            return;
                        }
                        await deliver(delivery.RoutingKey, message, delivery.BasicProperties, stoppingToken);
                        await channel.BasicAckAsync(delivery.DeliveryTag, false, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        // Closing the channel returns outstanding deliveries to the durable queue.
                        stopped.TrySetException(ex);
                    }
                };
                await channel.BasicConsumeAsync(queue, autoAck: false, consumer, stoppingToken);
                readiness?.Invoke(true);
                await stopped.Task.WaitAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "RabbitMQ subscription interrupted. Retrying.");
            }
            finally
            {
                readiness?.Invoke(false);
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    /// <summary>Deletes a queue on the existing connection, when available.</summary>
    public async Task DeleteQueueIfConnectedAsync(string queue, CancellationToken cancellationToken)
    {
        if (connection?.IsOpen != true)
            return;

        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.QueueDeleteAsync(queue, ifUnused: false, ifEmpty: false, cancellationToken: cancellationToken);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (publisher is not null)
            await publisher.DisposeAsync();
        if (connection is not null)
            await connection.DisposeAsync();
    }
}

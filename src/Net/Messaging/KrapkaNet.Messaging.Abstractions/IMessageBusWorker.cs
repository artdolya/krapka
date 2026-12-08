namespace KrapkaNet.Messaging.Abstractions;

/// <summary>Consumes deliveries for one workload.</summary>
public interface IMessageBusWorker<out TMessage>
{
    /// <summary>Gets whether the subscription is ready to receive deliveries.</summary>
    bool IsReady { get; }

    /// <summary>Runs the subscription until it stops. The handler completes after processing a delivery.</summary>
    /// <remarks>Transports with at-least-once delivery can invoke the handler more than once for a message.</remarks>
    Task RunAsync(Func<TMessage, CancellationToken, Task> handle, CancellationToken stoppingToken);
}

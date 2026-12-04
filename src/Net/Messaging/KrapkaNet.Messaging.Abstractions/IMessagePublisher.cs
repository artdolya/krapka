namespace KrapkaNet.Messaging.Abstractions;

/// <summary>Publishes messages of one type.</summary>
public interface IMessagePublisher<in TMessage>
{
    /// <summary>Completes when the transport accepts the publication.</summary>
    Task PublishAsync(TMessage message, CancellationToken cancellationToken = default);
}

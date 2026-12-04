using KrapkaNet.Messaging.Abstractions.Exceptions;

namespace KrapkaNet.Messaging.Abstractions;

/// <summary>Sends a request and awaits its matching reply.</summary>
public interface IMessageBusClient<in TRequest, TReply>
{
    /// <summary>Sends the request. Each concurrent call receives its own reply.</summary>
    /// <remarks>A timeout can occur after the receiver has accepted the request.</remarks>
    /// <exception cref="MessageBusUnavailableException">The transport cannot obtain a reply.</exception>
    /// <exception cref="InvalidDataException">The provider received a malformed reply.</exception>
    /// <exception cref="OperationCanceledException">The caller canceled the request.</exception>
    Task<TReply> RequestAsync(TRequest request, CancellationToken cancellationToken = default);
}

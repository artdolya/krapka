namespace KrapkaNet.Messaging.Abstractions.Exceptions;

/// <summary>A messaging operation could not complete because the transport was unavailable.</summary>
public sealed class MessageBusUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);

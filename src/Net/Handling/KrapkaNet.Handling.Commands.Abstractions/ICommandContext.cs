using KrapkaNet.Handling.Abstractions;

namespace KrapkaNet.Handling.Commands.Abstractions;

/// <summary>Provides a command, its request ID and the application state for this delivery.</summary>
public interface ICommandContext<out TCommand, out TState> : IHandlerContext<TCommand>
{
    /// <summary>Gets the application state, such as the stored receipt.</summary>
    TState State { get; }
}

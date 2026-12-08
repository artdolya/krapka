using System;
using System.Threading;
using System.Threading.Tasks;

namespace KrapkaNet.Handling.Commands;

/// <summary>A parsed command and the handler selected for its route.</summary>
public sealed class BoundCommand<TCommand, TState, TResult>
{
    private readonly Func<TState, CancellationToken, Task<TResult>> _accept;
    private readonly Func<TState, CancellationToken, Task<TResult>> _handle;

    internal BoundCommand(TCommand command, Func<TState, CancellationToken, Task<TResult>> accept,
        Func<TState, CancellationToken, Task<TResult>> handle)
    {
        Command = command;
        _accept = accept;
        _handle = handle;
    }

    /// <summary>Gets the command produced by the route's parser.</summary>
    public TCommand Command { get; }

    /// <summary>Accepts this command during intake.</summary>
    public Task<TResult> AcceptAsync(TState state, CancellationToken cancellationToken) =>
        _accept(state, cancellationToken);

    /// <summary>Executes this command using the supplied state.</summary>
    public Task<TResult> Handle(TState state, CancellationToken cancellationToken) =>
        _handle(state, cancellationToken);
}

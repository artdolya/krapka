using System;
using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Commands.Abstractions;
using KrapkaNet.Handling.Context;

namespace KrapkaNet.Handling.Commands;

/// <summary>Pairs a bound command with the state supplied for its current delivery.</summary>
public sealed class CommandContext<TCommand, TState> : HandlerContext<TCommand>, ICommandContext<TCommand, TState>
{
    /// <summary>Creates a context for a command delivery.</summary>
    public CommandContext(IHandlerContext<TCommand> command, TState state)
        : base(command?.RequestId ?? throw new ArgumentNullException(nameof(command)), command.Input)
    {
        State = state;
    }

    /// <inheritdoc />
    public TState State { get; }
}

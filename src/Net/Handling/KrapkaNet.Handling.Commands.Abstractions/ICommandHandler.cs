using KrapkaNet.Handling.Abstractions;
using System.Threading;
using System.Threading.Tasks;

namespace KrapkaNet.Handling.Commands.Abstractions;

/// <summary>Handles command intake and returns the application's acceptance receipt.</summary>
/// <typeparam name="TCommand">The command submitted by the caller.</typeparam>
/// <typeparam name="TReceipt">The receipt returned when the application accepts the command.</typeparam>
public interface ICommandHandler<in TCommand, TReceipt> : IHandler<IHandlerContext<TCommand>, TReceipt>
{
}

/// <summary>Accepts a command during intake and executes it through the inherited Handle method.</summary>
/// <typeparam name="TCommand">The parsed command.</typeparam>
/// <typeparam name="TState">Application state supplied with the command, such as a durable receipt.</typeparam>
/// <typeparam name="TResult">The result of acceptance or execution.</typeparam>
public interface ICommandHandler<in TCommand, in TState, TResult> : IHandler<ICommandContext<TCommand, TState>, TResult>
{
    /// <summary>Accepts the command during intake.</summary>
    Task<TResult> AcceptAsync(ICommandContext<TCommand, TState> context, CancellationToken cancellationToken);
}

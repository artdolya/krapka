using System.Threading;
using System.Threading.Tasks;
using KrapkaNet.Handling.Abstractions;

namespace KrapkaNet.Handling.Commands;

/// <summary>Accepts a command during intake and executes it through the inherited Handle method.</summary>
/// <typeparam name="TCommand">The parsed command.</typeparam>
/// <typeparam name="TState">Application state supplied with the command, such as a durable receipt.</typeparam>
/// <typeparam name="TResult">The result of acceptance or execution.</typeparam>
public interface ICommandHandler<in TCommand, in TState, TResult> : IHandler<ICommandContext<TCommand, TState>, TResult>
{
    /// <summary>Accepts the command during intake.</summary>
    Task<TResult> AcceptAsync(ICommandContext<TCommand, TState> context, CancellationToken cancellationToken);
}

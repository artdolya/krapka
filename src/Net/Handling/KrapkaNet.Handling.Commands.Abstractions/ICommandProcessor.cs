using KrapkaNet.Handling.Abstractions;

namespace KrapkaNet.Handling.Commands.Abstractions;

/// <summary>Processes a command in one delivery and returns its result to the caller.</summary>
public interface ICommandProcessor<in TCommand, TResult> : IHandler<IHandlerContext<TCommand>, TResult>
{
}

using KrapkaNet.Handling.Abstractions;

namespace KrapkaNet.Handling.Commands;

/// <summary>Handles command intake and returns the application's acceptance receipt.</summary>
/// <typeparam name="TCommand">The command submitted by the caller.</typeparam>
/// <typeparam name="TReceipt">The receipt returned when the application accepts the command.</typeparam>
public interface ICommandHandler<in TCommand, TReceipt> : IHandler<IHandlerContext<TCommand>, TReceipt>
{
}

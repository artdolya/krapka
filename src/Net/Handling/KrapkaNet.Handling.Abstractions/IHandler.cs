using System.Threading;
using System.Threading.Tasks;

namespace KrapkaNet.Handling.Abstractions;

/// <summary>Handles a typed invocation and returns its result.</summary>
public interface IHandler<in TContext, TResult> where TContext : IHandlerContext
{
    /// <summary>Runs the handler for this context using the caller's cancellation token.</summary>
    Task<TResult> Handle(TContext context, CancellationToken cancellationToken);
}

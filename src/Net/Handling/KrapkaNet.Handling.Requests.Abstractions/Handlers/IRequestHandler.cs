using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions.Requests;

namespace KrapkaNet.Handling.Requests.Abstractions.Handlers;

/// <summary>Handles a bound HTTP request and returns its typed result.</summary>
public interface IRequestHandler<TRequest, TResult> : IHandler<IHandlerContext<TRequest>, TResult>
    where TRequest : IRequest
{
}

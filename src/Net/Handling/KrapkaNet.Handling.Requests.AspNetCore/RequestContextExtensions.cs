using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Context;
using KrapkaNet.Handling.Requests.Abstractions.Requests;

namespace KrapkaNet.Handling.Requests.AspNetCore;

/// <summary>Creates the typed context for a bound HTTP request.</summary>
internal static class RequestContextExtensions
{
    /// <summary>Pairs the input bound by the endpoint with the current request ID.</summary>
    public static IHandlerContext<TRequest> WithInput<TRequest>(this IHandlerContext scope, TRequest input)
        where TRequest : IRequest
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(input);
        return new HandlerContext<TRequest>(scope.RequestId, input);
    }
}

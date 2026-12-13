using System;
using KrapkaNet.Handling.Abstractions;

namespace KrapkaNet.Handling.Context;

/// <summary>Carries a request identifier and its typed input into a handler.</summary>
public class HandlerContext<TInput> : IHandlerContext<TInput>
{
    /// <summary>Creates a context with the request identifier supplied at the entry point.</summary>
    public HandlerContext(Guid requestId, TInput input)
    {
        if (requestId == Guid.Empty)
            throw new ArgumentException("A nonempty request ID is required.", nameof(requestId));

        RequestId = requestId;
        Input = input;
    }

    /// <inheritdoc />
    public Guid RequestId { get; }

    /// <inheritdoc />
    public TInput Input { get; }
}

using System;

namespace KrapkaNet.Handling.Abstractions;

/// <summary>Identifies the request being handled.</summary>
public interface IHandlerContext
{
    /// <summary>Gets the global identifier supplied by the caller or assigned at the entry point.</summary>
    Guid RequestId { get; }
}

#pragma warning disable SA1402 // Keep the generic and non-generic forms of this contract together.
/// <summary>Pairs the request identifier with the input for a handler.</summary>
public interface IHandlerContext<out TInput> : IHandlerContext
{
    /// <summary>Gets the typed input for this invocation.</summary>
    TInput Input { get; }
}
#pragma warning restore SA1402

# KrapkaNet.Handling.Abstractions

`IHandler<TContext, TResult>` exposes one instance method, `Handle(context, cancellationToken)`. Its context carries the global `RequestId`. Use `IHandlerContext<TInput>` to give the handler a typed `Input`. At an HTTP endpoint the input is the bound request. At a worker it is the parsed command.

```csharp
public sealed class PrintHandler : IHandler<IHandlerContext<PrintJob>, PrintReceipt>
{
    public Task<PrintReceipt> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken) =>
        Task.FromResult(new PrintReceipt(context.RequestId, context.Input.Title));
}
```

This package holds the contracts only. `KrapkaNet.Handling.Context` supplies `HandlerContext<TInput>`, the context to create at an entry point.

The assembly targets .NET Standard 2.1. Both the request and command libraries reference this contract.

# KrapkaNet.Handling.Abstractions

`IHandler<TContext, TResult>` exposes one instance method, `Handle(context, cancellationToken)`. Its context carries the global `RequestId`. Use `IHandlerContext<TInput>` to give the handler a typed `Input`. At an HTTP endpoint the input is the bound request. At a worker it is the parsed command.

```csharp
Task<PrintReceipt> Submit(IHandler<IHandlerContext<PrintJob>, PrintReceipt> handler,
    Guid requestId, PrintJob job, CancellationToken cancellationToken) =>
    handler.Handle(new HandlerContext<PrintJob>(requestId, job), cancellationToken);
```

The assembly targets .NET Standard 2.1. Both the request and command libraries reference this contract.

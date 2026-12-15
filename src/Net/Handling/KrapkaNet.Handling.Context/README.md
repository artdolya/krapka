# KrapkaNet.Handling.Context

`HandlerContext<TInput>` is the ready-made context for an `IHandler<TContext, TResult>` from `KrapkaNet.Handling.Abstractions`. It pairs the request ID with the typed input and rejects an empty request ID.

Create it at the entry point, where the request ID is known, and pass it to the handler.

```csharp
Task<PrintReceipt> Submit(IHandler<IHandlerContext<PrintJob>, PrintReceipt> handler,
    Guid requestId, PrintJob job, CancellationToken cancellationToken) =>
    handler.Handle(new HandlerContext<PrintJob>(requestId, job), cancellationToken);
```

Derive from it to carry more data with the request. `CommandContext<TCommand, TState>` in `KrapkaNet.Handling.Commands` adds the state of a command delivery this way.

The assembly targets .NET Standard 2.1.

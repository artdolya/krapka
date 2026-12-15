# KrapkaNet.Handling.Commands.Abstractions

Contracts for typed command handling. Each interface inherits `Handle` from `IHandler<TContext, TResult>` in `KrapkaNet.Handling.Abstractions`. The request ID identifies the call, and `context.Input` holds the command.

Use `ICommandHandler<TCommand, TReceipt>` when a caller needs an acceptance receipt. For example, a gateway and a worker can both implement `ICommandHandler<PrintJob, PrintReceipt>`. The gateway implementation submits the job and waits for the worker's reply. The worker implementation records the job and returns its receipt. The application defines the transport, when acceptance is durable, and how printing proceeds after intake.

For a command that produces its final result on the same delivery, implement `ICommandProcessor<TCommand, TResult>`.

```csharp
public sealed class PrintProcessor : ICommandProcessor<PrintJob, PrintReceipt>
{
    public Task<PrintReceipt> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken) =>
        Task.FromResult(new PrintReceipt(context.RequestId, context.Input.Title));
}
```

For a command that is accepted on one delivery and executed on a later one, implement `ICommandHandler<TCommand, TState, TResult>`. Its `AcceptAsync` and `Handle` methods receive an `ICommandContext<TCommand, TState>`. That context adds the application state for the delivery, such as a stored receipt. `KrapkaNet.Handling.Commands` routes commands to these handlers.

The assembly targets .NET Standard 2.1.

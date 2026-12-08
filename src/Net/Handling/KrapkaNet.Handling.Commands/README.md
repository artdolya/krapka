# KrapkaNet.Handling.Commands

A .NET Standard 2.1 library for typed command processing. Its command interfaces inherit `Handle` from `IHandler<TContext, TResult>` in `KrapkaNet.Handling.Abstractions`. The request ID identifies the call, and `context.Input` holds the command.

Use `ICommandHandler<TCommand, TReceipt>` when a caller needs an acceptance receipt. For example, a gateway and a worker can both implement `ICommandHandler<PrintJob, PrintReceipt>`. The gateway implementation submits the job and waits for the worker’s reply. The worker implementation records the job and returns its receipt. The application defines the transport, when acceptance is durable, and how printing proceeds after intake.

For a command that produces its final result on the same delivery, implement `ICommandProcessor<TCommand, TResult>`.

To invoke both intake and execution through a command router, register an `ICommandHandler<TCommand, TState, TResult>`. Each route pairs a parser with a typed handler. The application supplies the request, command, state, and result types.

```csharp
var router = new CommandRouter<string, object, PrintQueue, PrintReceipt>();
router.Register("print", text => string.IsNullOrWhiteSpace(text) ? null : new PrintJob(text),
    new PrintHandler());

// On intake
var incoming = router.Bind("print", requestId, "Quarterly report");
if (incoming != null)
    await incoming.AcceptAsync(queue, cancellationToken);

// On a later delivery, use the original request ID, route and payload.
var delivery = router.Bind("print", requestId, "Quarterly report");
if (delivery != null)
    await delivery.Handle(queue, cancellationToken);
```

The application's `PrintHandler` implements `ICommandHandler<PrintJob, PrintQueue, PrintReceipt>`. Its `AcceptAsync` method records the job. On the execution delivery, `Handle` prints it. Both methods receive the command in `context.Input`, its originating `context.RequestId`, the queue in `context.State`, and the caller's cancellation token. A test can invoke execution through the shared handler interface.

```csharp
IHandler<ICommandContext<PrintJob, PrintQueue>, PrintReceipt> handler = new PrintHandler();
var input = new HandlerContext<PrintJob>(requestId, new PrintJob("Quarterly report"));
var execution = new CommandContext<PrintJob, PrintQueue>(input, queue);
var receipt = await handler.Handle(execution, cancellationToken);
```

Route names are case-sensitive. Registering the same name twice throws `ArgumentException`. Binding returns `null` for an unknown route or when the parser returns `null`. The caller controls persistence, retries, and when it calls `AcceptAsync` and `Handle`. Create the router in the same scope as its handlers.

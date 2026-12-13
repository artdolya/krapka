# KrapkaNet.Handling.DependencyInjection

A .NET Standard 2.1 library that finds the handlers of an assembly and registers them in a dependency injection container. A host calls it once at startup. A new handler class then needs no registration line of its own.

```csharp
builder.Services.AddHandlers(typeof(PrintHandler).Assembly);
```

A handler class is a class that can be created and implements `IHandler<TContext, TResult>` from `KrapkaNet.Handling.Abstractions`, directly or through a contract that inherits it, such as `ICommandProcessor<TCommand, TResult>` in `KrapkaNet.Handling.Commands`. Internal classes are found. Abstract classes and private nested classes are left out.

## What is registered

Each class is registered under its most specific contracts. `PrintHandler` below is resolved as `ICommandProcessor<PrintJob, PrintReceipt>` and not as the `IHandler` interface that this contract inherits. Two classes can therefore accept and process the same command through two different contracts.

```csharp
internal sealed class PrintHandler : ICommandProcessor<PrintJob, PrintReceipt>
{
    public Task<PrintReceipt> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken) =>
        Task.FromResult(new PrintReceipt(context.RequestId));
}
```

Handlers are scoped by default. Pass another lifetime as the second argument.

## Generic handlers

A generic handler class with one type parameter is registered once for every type that fits the constraints of that parameter. The types are looked for in the assemblies that declare the constraints and in the assembly of the handler.

```csharp
public abstract record QueueCommand(Guid QueueId);
public sealed record PauseQueue(Guid QueueId) : QueueCommand(QueueId);
public sealed record ResumeQueue(Guid QueueId) : QueueCommand(QueueId);

internal sealed class ForwardToWorker<TCommand> : ICommandHandler<TCommand, PrintReceipt>
    where TCommand : QueueCommand
{
    // Sends the command to a worker and returns its receipt.
}
```

`AddHandlers` registers `ForwardToWorker<PauseQueue>` and `ForwardToWorker<ResumeQueue>`.

## When registration stops

`AddHandlers` throws `InvalidOperationException` at startup in these cases, so that a mistake does not wait for the first message:

- Two classes implement the same contract, or the contract was registered earlier with another implementation.
- A generic handler class has more than one type parameter.
- The type parameter of a generic handler class names no base class or interface, or no type fits it.

Calling `AddHandlers` twice for the same assembly changes nothing.

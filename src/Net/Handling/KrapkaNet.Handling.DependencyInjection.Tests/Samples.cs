using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Commands.Abstractions;

namespace KrapkaNet.Handling.DependencyInjection.Tests;

/// <summary>The handlers that a search of this assembly finds. Together they must register without a conflict.</summary>
public static class Samples
{
    public sealed record PrintJob(string Document);

    public sealed record PrintReceipt(Guid RequestId);

    public sealed record PrintQueue(string Name);

    public sealed record Ping(string Text);

    public sealed record Echo(string Text);

    public abstract record QueueCommand(Guid QueueId);

    public sealed record PauseQueue(Guid QueueId) : QueueCommand(QueueId);

    public sealed record ResumeQueue(Guid QueueId) : QueueCommand(QueueId);

    internal sealed class PrintProcessor : ICommandProcessor<PrintJob, PrintReceipt>
    {
        public Task<PrintReceipt> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken) =>
            Task.FromResult(new PrintReceipt(context.RequestId));
    }

    // Shares its base handler interface with PrintProcessor, and differs in its contract.
    internal sealed class AcceptPrint : ICommandHandler<PrintJob, PrintReceipt>
    {
        public Task<PrintReceipt> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken) =>
            Task.FromResult(new PrintReceipt(context.RequestId));
    }

    internal sealed class StagedPrint : ICommandHandler<PrintJob, PrintQueue, PrintReceipt>
    {
        public Task<PrintReceipt> AcceptAsync(ICommandContext<PrintJob, PrintQueue> context, CancellationToken cancellationToken) =>
            Task.FromResult(new PrintReceipt(context.RequestId));

        public Task<PrintReceipt> Handle(ICommandContext<PrintJob, PrintQueue> context, CancellationToken cancellationToken) =>
            Task.FromResult(new PrintReceipt(context.RequestId));
    }

    internal sealed class PingAndEcho : ICommandProcessor<Ping, string>, ICommandProcessor<Echo, string>
    {
        public Task<string> Handle(IHandlerContext<Ping> context, CancellationToken cancellationToken) =>
            Task.FromResult("pong");

        public Task<string> Handle(IHandlerContext<Echo> context, CancellationToken cancellationToken) =>
            Task.FromResult(context.Input.Text);
    }

    // Implements the base interface itself, without a contract in between.
    internal sealed class CountLetters : IHandler<IHandlerContext<Ping>, int>
    {
        public Task<int> Handle(IHandlerContext<Ping> context, CancellationToken cancellationToken) =>
            Task.FromResult(context.Input.Text.Length);
    }

    internal abstract class UnfinishedHandler : ICommandProcessor<PrintJob, string>
    {
        public abstract Task<string> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken);
    }

    internal sealed class ForwardToWorker<TCommand> : ICommandHandler<TCommand, PrintReceipt>
        where TCommand : QueueCommand
    {
        public Task<PrintReceipt> Handle(IHandlerContext<TCommand> context, CancellationToken cancellationToken) =>
            Task.FromResult(new PrintReceipt(context.Input.QueueId));
    }
}

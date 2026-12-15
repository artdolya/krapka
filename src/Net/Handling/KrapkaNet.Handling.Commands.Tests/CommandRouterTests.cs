using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Commands.Abstractions;
using KrapkaNet.Handling.Context;
using Xunit;

namespace KrapkaNet.Handling.Commands.Tests;

public class CommandRouterTests
{
    [Fact]
    public async Task SharedHandleExecutesTheCommandDirectly()
    {
        var implementation = new Handler<Rename>();
        IHandler<ICommandContext<Rename, string>, Invocation> handler = implementation;
        var input = new HandlerContext<Rename>(Guid.NewGuid(), new Rename("garden"));
        var context = new CommandContext<Rename, string>(input, "stored receipt");
        using var cancellation = new CancellationTokenSource();

        var result = await handler.Handle(context, cancellation.Token);

        Assert.Equal(new Invocation("executed", input.RequestId, input.Input, context.State, cancellation.Token), result);
        Assert.Equal(0, implementation.AcceptCalls);
        Assert.Equal(1, implementation.HandleCalls);
    }

    [Fact]
    public async Task BoundCommandsRunTheirOwnHandlersWithTheContextAndTokenForEachStage()
    {
        var router = new CommandRouter<string, object, string, Invocation>();
        router.Register("rename", name => new Rename(name), new Handler<Rename>());
        router.Register("resize", text => new Resize(int.Parse(text)), new Handler<Resize>());
        using var acceptance = new CancellationTokenSource();
        using var execution = new CancellationTokenSource();

        var renameId = Guid.NewGuid();
        var resizeId = Guid.NewGuid();
        var rename = router.Bind("rename", renameId, "garden");
        var resize = router.Bind("resize", resizeId, "42");

        Assert.NotNull(rename);
        Assert.NotNull(resize);
        Assert.Equal(new Rename("garden"), Assert.IsType<Rename>(rename.Command));
        Assert.Equal(new Resize(42), Assert.IsType<Resize>(resize.Command));
        Assert.Equal(new Invocation("accepted", renameId, rename.Command, "inbox", acceptance.Token),
            await rename.AcceptAsync("inbox", acceptance.Token));
        Assert.Equal(new Invocation("executed", resizeId, resize.Command, "worker", execution.Token),
            await resize.Handle("worker", execution.Token));
        Assert.Equal(new Invocation("executed", renameId, rename.Command, "worker", execution.Token),
            await rename.Handle("worker", execution.Token));
    }

    [Fact]
    public async Task ExecutionRedeliveryCallsHandleWithoutRepeatingIntake()
    {
        var router = new CommandRouter<string, object, string, Invocation>();
        var handler = new Handler<Rename>();
        router.Register("rename", name => new Rename(name), handler);
        var requestId = Guid.NewGuid();
        var intake = router.Bind("rename", requestId, "garden");
        Assert.NotNull(intake);

        await intake.AcceptAsync("pending", CancellationToken.None);
        Assert.Equal(1, handler.AcceptCalls);
        Assert.Equal(0, handler.HandleCalls);

        for (var delivery = 0; delivery < 2; delivery++)
        {
            var command = router.Bind("rename", requestId, "garden");
            Assert.NotNull(command);
            await command.Handle("stored receipt", CancellationToken.None);
        }

        Assert.Equal(1, handler.AcceptCalls);
        Assert.Equal(2, handler.HandleCalls);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("RENAME")]
    [InlineData(null)]
    public void UnregisteredRoutesSkipParsing(string? route)
    {
        var router = new CommandRouter<string, object, string, Invocation>();
        router.Register<Rename>("rename", _ => throw new InvalidOperationException(), new Handler<Rename>());

        Assert.Null(router.Bind(route, Guid.NewGuid(), "garden"));
    }

    [Fact]
    public void InvalidInputProducesNoBoundCommand()
    {
        var router = new CommandRouter<string, object, string, Invocation>();
        router.Register("resize", text => int.TryParse(text, out var size) ? new Resize(size) : null,
            new Handler<Resize>());

        Assert.Null(router.Bind("resize", Guid.NewGuid(), "large"));
    }

    [Fact]
    public async Task BothStagesPropagateCancellationFromTheHandler()
    {
        var router = new CommandRouter<string, object, string, Invocation>();
        router.Register("rename", name => new Rename(name), new Handler<Rename>());
        var bound = router.Bind("rename", Guid.NewGuid(), "garden");
        Assert.NotNull(bound);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var acceptError = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => bound.AcceptAsync("inbox", cancellation.Token));
        var executeError = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => bound.Handle("worker", cancellation.Token));

        Assert.Equal(cancellation.Token, acceptError.CancellationToken);
        Assert.Equal(cancellation.Token, executeError.CancellationToken);
    }

    [Fact]
    public void DuplicateRouteIsRejectedAndTheOriginalRegistrationStillWorks()
    {
        var router = new CommandRouter<string, object, string, Invocation>();
        router.Register("edit", name => new Rename(name), new Handler<Rename>());

        Assert.Throws<ArgumentException>(() =>
            router.Register("edit", text => new Resize(int.Parse(text)), new Handler<Resize>()));

        Assert.IsType<Rename>(router.Bind("edit", Guid.NewGuid(), "garden")?.Command);
    }

    private sealed record Rename(string Name);
    private sealed record Resize(int Size);
    private sealed record Invocation(string Stage, Guid RequestId, object Command, string State, CancellationToken Token);

    private sealed class Handler<T> : ICommandHandler<T, string, Invocation> where T : class
    {
        public int AcceptCalls { get; private set; }
        public int HandleCalls { get; private set; }

        public Task<Invocation> AcceptAsync(ICommandContext<T, string> context, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            AcceptCalls++;
            return Task.FromResult(new Invocation("accepted", context.RequestId, context.Input, context.State, cancellationToken));
        }

        public Task<Invocation> Handle(ICommandContext<T, string> context, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            HandleCalls++;
            return Task.FromResult(new Invocation("executed", context.RequestId, context.Input, context.State, cancellationToken));
        }
    }
}

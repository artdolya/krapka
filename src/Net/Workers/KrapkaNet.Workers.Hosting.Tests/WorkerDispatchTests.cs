using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace KrapkaNet.Workers.Hosting.Tests;

public class WorkerDispatchTests
{
    [Fact]
    public async Task ConcurrentDeliveriesOwnSeparateScopesUntilTheirHandlersFinish()
    {
        await using var services = new ServiceCollection().AddScoped(_ => new Handler()).BuildServiceProvider();
        using var worker = new DispatchWorker(services.GetRequiredService<IServiceScopeFactory>());
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var started = new TaskCompletionSource<Handler>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pendingReply = worker.ReplyAsync(async (handler, token) =>
        {
            Assert.Equal(deadline.Token, token);
            started.SetResult(handler);
            await release.Task.WaitAsync(token);
            return 42;
        }, deadline.Token);
        var activeHandler = await started.Task.WaitAsync(deadline.Token);

        Handler? failedHandler = null;
        await Assert.ThrowsAsync<IOException>(() => worker.ExecuteDeliveryAsync((handler, token) =>
        {
            Assert.Equal(deadline.Token, token);
            failedHandler = handler;
            return Task.FromException(new IOException("Delivery failed."));
        }, deadline.Token));

        Assert.NotNull(failedHandler);
        Assert.NotSame(activeHandler, failedHandler);
        Assert.True(failedHandler.Disposed);
        Assert.False(activeHandler.Disposed);
        release.SetResult();
        Assert.Equal(42, await pendingReply.WaitAsync(deadline.Token));
        Assert.True(activeHandler.Disposed);
    }

    private sealed class DispatchWorker(IServiceScopeFactory scopes) : WorkerBackgroundService(scopes, NullLogger.Instance)
    {
        public Task<int> ReplyAsync(Func<Handler, CancellationToken, Task<int>> handle, CancellationToken token) =>
            DispatchScopedAsync(handle, token);

        public Task ExecuteDeliveryAsync(Func<Handler, CancellationToken, Task> handle, CancellationToken token) =>
            DispatchScopedAsync(handle, token);

        protected override Task RunWorkerAsync(CancellationToken stoppingToken) => Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private sealed class Handler : IAsyncDisposable
    {
        public bool Disposed { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await Task.Yield();
            Disposed = true;
        }
    }
}

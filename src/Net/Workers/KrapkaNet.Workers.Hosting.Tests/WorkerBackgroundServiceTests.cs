using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace KrapkaNet.Workers.Hosting.Tests;

public class WorkerBackgroundServiceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RechecksReadinessWhenAWorkerReturnsOrThrows(bool failFirstRun)
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var attempts = new List<string>();
        var readyChecks = 0;
        var runs = 0;
        var restarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Task<bool> CheckAsync(CancellationToken token)
        {
            attempts.Add("check");
            return Task.FromResult(++readyChecks > 1);
        }

        Task RunAsync(CancellationToken token)
        {
            attempts.Add("run");
            if (++runs == 1)
                return failFirstRun ? Task.FromException(new IOException("Connection closed.")) : Task.CompletedTask;

            restarted.SetResult();
            return Task.Delay(Timeout.Infinite, token);
        }

        using var worker = new TestWorker(services.GetRequiredService<IServiceScopeFactory>(), CheckAsync, RunAsync,
            TimeSpan.FromMilliseconds(5));
        await worker.StartAsync(CancellationToken.None);
        await restarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(["check", "check", "run", "check", "run"], attempts);
    }

    [Fact]
    public async Task ShutdownInterruptsBackoffWhenReadinessFails()
    {
        using var services = new ServiceCollection().BuildServiceProvider();
        var checkedReadiness = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runs = 0;
        Task<bool> CheckAsync(CancellationToken token)
        {
            checkedReadiness.TrySetResult();
            return Task.FromException<bool>(new IOException("Dependency unavailable."));
        }

        using var worker = new TestWorker(services.GetRequiredService<IServiceScopeFactory>(), CheckAsync, _ =>
        {
            runs++;
            return Task.CompletedTask;
        }, TimeSpan.FromHours(1));
        await worker.StartAsync(CancellationToken.None);
        await checkedReadiness.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await worker.StopAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(0, runs);
        Assert.True(worker.ExecuteTask!.IsCompleted);
    }

    private sealed class TestWorker(IServiceScopeFactory scopes, Func<CancellationToken, Task<bool>> isReady,
        Func<CancellationToken, Task> run, TimeSpan retryDelay)
        : WorkerBackgroundService(scopes, NullLogger.Instance, isReady, retryDelay)
    {
        protected override Task RunWorkerAsync(CancellationToken stoppingToken) => run(stoppingToken);
    }
}

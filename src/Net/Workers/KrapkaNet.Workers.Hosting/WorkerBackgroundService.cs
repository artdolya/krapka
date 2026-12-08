using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KrapkaNet.Workers.Hosting;

/// <summary>Runs a long-lived worker after its prerequisites are ready and restarts it after an interruption.</summary>
public abstract class WorkerBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory scopes;
    private readonly Func<CancellationToken, Task<bool>>? isReady;
    private readonly TimeSpan retryDelay;

    /// <summary>Creates a worker with an optional readiness check and a retry delay that defaults to three seconds.</summary>
    protected WorkerBackgroundService(IServiceScopeFactory scopes, ILogger logger,
        Func<CancellationToken, Task<bool>>? isReady = null, TimeSpan? retryDelay = null)
    {
        this.scopes = scopes ?? throw new ArgumentNullException(nameof(scopes));
        Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.isReady = isReady;
        this.retryDelay = retryDelay ?? TimeSpan.FromSeconds(3);
        if (this.retryDelay.TotalMilliseconds is < 1 or > uint.MaxValue - 1)
            throw new ArgumentOutOfRangeException(nameof(retryDelay), "Specify a delay between 1 and 4294967294 milliseconds.");
    }

    /// <summary>Gets the logger for the concrete worker.</summary>
    protected ILogger Logger { get; }

    /// <summary>Resolves a handler in a new scope and disposes the scope after the delivery finishes.</summary>
    protected async Task DispatchScopedAsync<THandler>(Func<THandler, CancellationToken, Task> handle,
        CancellationToken cancellationToken) where THandler : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        await handle(scope.ServiceProvider.GetRequiredService<THandler>(), cancellationToken);
    }

    /// <summary>Runs a handler in a new scope and returns its result after the scope is disposed.</summary>
    protected async Task<TResult> DispatchScopedAsync<THandler, TResult>(Func<THandler, CancellationToken, Task<TResult>> handle,
        CancellationToken cancellationToken) where THandler : notnull
    {
        await using var scope = scopes.CreateAsyncScope();
        return await handle(scope.ServiceProvider.GetRequiredService<THandler>(), cancellationToken);
    }

    /// <summary>Runs a subscription or processing loop until interrupted or canceled. Returning requests a restart.</summary>
    protected abstract Task RunWorkerAsync(CancellationToken stoppingToken);

    /// <inheritdoc/>
    protected sealed override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (isReady is null || await isReady(stoppingToken))
                    await RunWorkerAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                Logger.LogWarning(ex, "Worker {Worker} interrupted. Retrying in {RetryDelay}.", GetType().Name, retryDelay);
            }

            await Task.Delay(retryDelay, stoppingToken);
        }
    }
}

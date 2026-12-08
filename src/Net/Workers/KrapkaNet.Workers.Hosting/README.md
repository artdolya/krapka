# KrapkaNet.Workers.Hosting

`WorkerBackgroundService` runs a long-lived subscription or processing loop in a .NET host. Register the concrete worker with `AddHostedService<TWorker>()`. Pass the base constructor a scope factory, a logger, and an optional asynchronous readiness check. For example, a worker can wait for its storage schema before opening a subscription.

Implement `RunWorkerAsync` to subscribe to the transport or drain work until the supplied token is canceled. Call `DispatchScopedAsync<THandler>` for each delivery, or `DispatchScopedAsync<THandler, TResult>` when the caller expects a result. Each call resolves its handler in a fresh scope, forwards the delivery's cancellation token, and awaits the handler and scope disposal. Handler exceptions propagate to the transport.

If readiness returns false, a check or run throws, or the run returns, the service waits before checking readiness again. The delay defaults to three seconds and can be set in the base constructor. Host shutdown cancels the active check, run, or delay. The transport owns delivery acknowledgments and the application owns idempotency.

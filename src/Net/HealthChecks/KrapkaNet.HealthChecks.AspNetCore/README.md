# KrapkaNet.HealthChecks.AspNetCore

`MapHealthProbes` maps the two endpoints an orchestrator probes. The library targets .NET 8 and uses the ASP.NET Core shared framework.

| Endpoint | Runs | Use for |
| --- | --- | --- |
| `/health/live` | No health checks. It answers while the process serves HTTP. | Liveness and startup probes. |
| `/health/ready` | The health checks tagged `ready`. | Readiness probes. |

Register a readiness gate with `AddReadinessCheck<TCheck>`, which applies the tag for you. A check registered any other way stays out of readiness unless you tag it with `HealthProbeEndpoints.ReadyTag`.

```csharp
using KrapkaNet.HealthChecks.AspNetCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks()
    .AddReadinessCheck<QueueReadiness>("queue-consumer", timeout: TimeSpan.FromSeconds(4));
var app = builder.Build();
app.MapHealthProbes();
app.Run();

internal sealed class QueueReadiness : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(HealthCheckResult.Healthy());
}
```

Each endpoint answers in plain text. Readiness returns `503 Unhealthy` when any of its checks fails and `200` otherwise. A check that exceeds its timeout is canceled and counted as failed. Without a timeout, a check runs until it completes or the caller abandons the request.

Pass a prefix to move both endpoints, for example `app.MapHealthProbes("/internal/health")`. The call returns the route group that contains them, so a convention such as `AllowAnonymous()` or `RequireHost(...)` applies to both. Call `MapHealthProbes` on a route group to inherit that group's prefix and conventions.

`AddReadinessCheck<TCheck>` resolves the check from the container when it is registered there. Otherwise it constructs the check with dependencies from the container on each probe. Register the check as a singleton when other components share its state.

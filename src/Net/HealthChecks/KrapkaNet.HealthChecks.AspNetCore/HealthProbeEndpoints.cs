using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;

namespace KrapkaNet.HealthChecks.AspNetCore;

/// <summary>Maps the liveness and readiness endpoints that an orchestrator probes.</summary>
public static class HealthProbeEndpoints
{
    /// <summary>The tag that makes a health check gate the readiness endpoint.</summary>
    public const string ReadyTag = "ready";

    /// <summary>
    /// Maps <c>{prefix}/live</c>, which runs no health checks, and <c>{prefix}/ready</c>, which runs the checks
    /// tagged with <see cref="ReadyTag"/>.
    /// </summary>
    /// <param name="endpoints">The application or route group that receives both endpoints.</param>
    /// <param name="prefix">The route prefix shared by both endpoints.</param>
    /// <returns>A builder whose conventions apply to both endpoints.</returns>
    public static RouteGroupBuilder MapHealthProbes(this IEndpointRouteBuilder endpoints, string prefix = "/health")
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);

        var probes = endpoints.MapGroup(prefix);
        probes.MapHealthChecks("/live", new HealthCheckOptions { Predicate = _ => false });
        probes.MapHealthChecks("/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) });
        return probes;
    }
}

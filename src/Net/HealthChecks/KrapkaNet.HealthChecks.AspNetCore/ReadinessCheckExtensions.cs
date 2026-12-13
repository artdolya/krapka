using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KrapkaNet.HealthChecks.AspNetCore;

/// <summary>Registers the health checks that gate the readiness endpoint.</summary>
public static class ReadinessCheckExtensions
{
    /// <summary>
    /// Registers a health check tagged with <see cref="HealthProbeEndpoints.ReadyTag"/>. The check is resolved from
    /// the container when registered there and constructed from it otherwise.
    /// </summary>
    /// <typeparam name="TCheck">The health check to run on each readiness probe.</typeparam>
    /// <param name="builder">The health check registrations of the host.</param>
    /// <param name="name">The unique name of the check.</param>
    /// <param name="timeout">The time after which a probe cancels the check and reports it as unhealthy.</param>
    /// <returns>The same builder, for chaining further registrations.</returns>
    public static IHealthChecksBuilder AddReadinessCheck<TCheck>(this IHealthChecksBuilder builder, string name,
        TimeSpan? timeout = null) where TCheck : class, IHealthCheck
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        string[] tags = [HealthProbeEndpoints.ReadyTag];
        return timeout is { } limit
            ? builder.AddCheck<TCheck>(name, failureStatus: null, tags, limit)
            : builder.AddCheck<TCheck>(name, failureStatus: null, tags);
    }
}

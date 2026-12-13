using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace KrapkaNet.HealthChecks.AspNetCore.Tests;

public class HealthProbeEndpointTests
{
    [Fact]
    public async Task LivenessAnswersWhileEveryCheckFails()
    {
        await using var app = await StartApp(checks => checks
            .AddReadinessCheck<Failing>("gate")
            .AddCheck<Failing>("diagnostic"));
        using var client = app.GetTestClient();

        using var live = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal("Healthy", await live.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ReadinessIgnoresChecksWithoutTheReadyTag()
    {
        await using var app = await StartApp(checks => checks
            .AddReadinessCheck<Passing>("gate")
            .AddCheck<Failing>("diagnostic"));
        using var client = app.GetTestClient();

        using var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Fact]
    public async Task ReadinessFailsWhenAnyGateFails()
    {
        await using var app = await StartApp(checks => checks
            .AddReadinessCheck<Passing>("first")
            .AddCheck<Failing>("second", tags: [HealthProbeEndpoints.ReadyTag]));
        using var client = app.GetTestClient();

        using var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal("Unhealthy", await ready.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ReadinessFailsWhenAGateExceedsItsTimeout()
    {
        await using var app = await StartApp(checks => checks
            .AddReadinessCheck<Stalled>("gate", timeout: TimeSpan.FromMilliseconds(50)));
        using var client = app.GetTestClient();

        using var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Fact]
    public async Task AReadinessGateSharesItsRegisteredInstance()
    {
        var gate = new Switch();
        await using var app = await StartApp(checks =>
        {
            checks.Services.AddSingleton(gate);
            checks.AddReadinessCheck<Switch>("gate");
        });
        using var client = app.GetTestClient();

        using var waiting = await client.GetAsync("/health/ready");
        gate.IsReady = true;
        using var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, waiting.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Fact]
    public async Task ThePrefixMovesBothEndpointsAndConventionsApplyToBoth()
    {
        await using var app = await StartApp(_ => { }, routes => routes.MapHealthProbes("/internal/status").AllowAnonymous());
        using var client = app.GetTestClient();

        using var live = await client.GetAsync("/internal/status/live");
        using var ready = await client.GetAsync("/internal/status/ready");
        using var defaultPath = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, defaultPath.StatusCode);
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints;
        Assert.Equal(2, endpoints.Count);
        Assert.All(endpoints, endpoint => Assert.NotNull(endpoint.Metadata.GetMetadata<IAllowAnonymous>()));
    }

    [Fact]
    public async Task ARouteGroupContributesItsPrefix()
    {
        await using var app = await StartApp(_ => { }, routes => routes.MapGroup("/internal").MapHealthProbes());
        using var client = app.GetTestClient();

        using var live = await client.GetAsync("/internal/health/live");

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task ABlankPrefixOrCheckNameIsRejected(string blank)
    {
        await using var app = await StartApp(_ => { }, _ => { });

        Assert.Throws<ArgumentException>(() => app.MapHealthProbes(blank));
        Assert.Throws<ArgumentException>(() =>
            new ServiceCollection().AddHealthChecks().AddReadinessCheck<Passing>(blank));
    }

    private static async Task<WebApplication> StartApp(Action<IHealthChecksBuilder> register,
        Action<IEndpointRouteBuilder>? map = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        register(builder.Services.AddHealthChecks());
        var app = builder.Build();
        (map ?? (routes => routes.MapHealthProbes()))(app);
        await app.StartAsync();
        return app;
    }

    private sealed class Passing : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Healthy());
    }

    private sealed class Failing : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(HealthCheckResult.Unhealthy());
    }

    private sealed class Stalled : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return HealthCheckResult.Healthy();
        }
    }

    private sealed class Switch : IHealthCheck
    {
        public bool IsReady { get; set; }

        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(IsReady ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy());
    }
}

using System.Reflection;
using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Commands.Abstractions;
using KrapkaNet.Handling.Context;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static KrapkaNet.Handling.DependencyInjection.Tests.Samples;

namespace KrapkaNet.Handling.DependencyInjection.Tests;

public class HandlerRegistrationTests
{
    private static readonly Assembly Assembly = typeof(Samples).Assembly;

    [Fact]
    public void RegistersEachHandlerOfTheAssemblyUnderItsOwnContracts()
    {
        var services = new ServiceCollection().AddHandlers(Assembly);

        Assert.Equal(typeof(PrintProcessor), Implementation<ICommandProcessor<PrintJob, PrintReceipt>>(services));
        Assert.Equal(typeof(AcceptPrint), Implementation<ICommandHandler<PrintJob, PrintReceipt>>(services));
        Assert.Equal(typeof(StagedPrint), Implementation<ICommandHandler<PrintJob, PrintQueue, PrintReceipt>>(services));
        Assert.Equal(typeof(PingAndEcho), Implementation<ICommandProcessor<Ping, string>>(services));
        Assert.Equal(typeof(PingAndEcho), Implementation<ICommandProcessor<Echo, string>>(services));
        Assert.Equal(typeof(CountLetters), Implementation<IHandler<IHandlerContext<Ping>, int>>(services));
        Assert.All(services, descriptor => Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime));
    }

    [Fact]
    public void LeavesOutInheritedContractsAbstractClassesAndPrivateNestedClasses()
    {
        var services = new ServiceCollection().AddHandlers(Assembly);

        // PrintProcessor and AcceptPrint both inherit this interface. Registering it would make them compete.
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IHandler<IHandlerContext<PrintJob>, PrintReceipt>));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ICommandProcessor<PrintJob, string>));
        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(SecondPrintProcessor));
    }

    [Fact]
    public void RegistersAGenericHandlerOnceForEveryTypeThatFitsItsConstraint()
    {
        var services = new ServiceCollection().AddHandlers(Assembly);

        Assert.Equal(typeof(ForwardToWorker<PauseQueue>), Implementation<ICommandHandler<PauseQueue, PrintReceipt>>(services));
        Assert.Equal(typeof(ForwardToWorker<ResumeQueue>), Implementation<ICommandHandler<ResumeQueue, PrintReceipt>>(services));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ICommandHandler<QueueCommand, PrintReceipt>));
    }

    [Fact]
    public async Task AScopeResolvesHandlersThatHandleTheirCommands()
    {
        await using var provider = new ServiceCollection().AddHandlers(Assembly).BuildServiceProvider(validateScopes: true);
        await using var scope = provider.CreateAsyncScope();
        var requestId = Guid.NewGuid();
        var queueId = Guid.NewGuid();

        var printed = await scope.ServiceProvider.GetRequiredService<ICommandProcessor<PrintJob, PrintReceipt>>()
            .Handle(new HandlerContext<PrintJob>(requestId, new PrintJob("report")), CancellationToken.None);
        var paused = await scope.ServiceProvider.GetRequiredService<ICommandHandler<PauseQueue, PrintReceipt>>()
            .Handle(new HandlerContext<PauseQueue>(requestId, new PauseQueue(queueId)), CancellationToken.None);

        Assert.Equal(new PrintReceipt(requestId), printed);
        Assert.Equal(new PrintReceipt(queueId), paused);
    }

    [Fact]
    public void UsesTheRequestedLifetime()
    {
        var services = new ServiceCollection().AddHandlers(Assembly, ServiceLifetime.Singleton);

        Assert.NotEmpty(services);
        Assert.All(services, descriptor => Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime));
    }

    [Fact]
    public void RegisteringTheSameAssemblyTwiceChangesNothing()
    {
        var services = new ServiceCollection().AddHandlers(Assembly);
        var registered = services.Count;

        services.AddHandlers(Assembly);

        Assert.Equal(registered, services.Count);
    }

    [Fact]
    public void TwoClassesForOneContractStopRegistration()
    {
        var error = Assert.Throws<InvalidOperationException>(() => new ServiceCollection()
            .AddHandlers(new[] { typeof(PrintProcessor), typeof(SecondPrintProcessor) }, ServiceLifetime.Scoped));

        Assert.Contains(nameof(PrintProcessor), error.Message);
        Assert.Contains(nameof(SecondPrintProcessor), error.Message);
    }

    [Fact]
    public void AContractThatWasRegisteredByHandStopsRegistration()
    {
        var services = new ServiceCollection();
        services.AddScoped<ICommandProcessor<PrintJob, PrintReceipt>>(_ => new SecondPrintProcessor());

        var error = Assert.Throws<InvalidOperationException>(() => services.AddHandlers(Assembly));

        Assert.Contains(nameof(PrintProcessor), error.Message);
    }

    [Theory]
    [InlineData(typeof(Unconstrained<>))]
    [InlineData(typeof(TwoParameters<,>))]
    [InlineData(typeof(FitsNothing<>))]
    public void AGenericHandlerThatCannotBeClosedStopsRegistration(Type handler)
    {
        var error = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddHandlers(new[] { handler }, ServiceLifetime.Scoped));

        Assert.Contains("cannot be registered", error.Message);
    }

    private static Type? Implementation<TService>(IServiceCollection services) =>
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(TService)).ImplementationType;

    private interface INobodyImplementsThis
    {
    }

    // The classes below would break a search of the assembly. A private nested class is left out of it.
    private sealed class SecondPrintProcessor : ICommandProcessor<PrintJob, PrintReceipt>
    {
        public Task<PrintReceipt> Handle(IHandlerContext<PrintJob> context, CancellationToken cancellationToken) =>
            Task.FromResult(new PrintReceipt(Guid.Empty));
    }

    private sealed class Unconstrained<TCommand> : ICommandProcessor<TCommand, string>
    {
        public Task<string> Handle(IHandlerContext<TCommand> context, CancellationToken cancellationToken) =>
            Task.FromResult(string.Empty);
    }

    private sealed class TwoParameters<TCommand, TResult> : ICommandProcessor<TCommand, TResult>
    {
        public Task<TResult> Handle(IHandlerContext<TCommand> context, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FitsNothing<TCommand> : ICommandProcessor<TCommand, string>
        where TCommand : INobodyImplementsThis
    {
        public Task<string> Handle(IHandlerContext<TCommand> context, CancellationToken cancellationToken) =>
            Task.FromResult(string.Empty);
    }
}

using Xunit;

namespace KrapkaNet.Handling.Context.Tests;

public class HandlerContextTests
{
    [Fact]
    public void KeepsTheRequestIdAndInputItWasCreatedWith()
    {
        var requestId = Guid.NewGuid();
        var job = new PrintJob("Quarterly report");

        var context = new HandlerContext<PrintJob>(requestId, job);

        Assert.Equal(requestId, context.RequestId);
        Assert.Same(job, context.Input);
    }

    [Fact]
    public void RejectsAnEmptyRequestId()
    {
        var error = Assert.Throws<ArgumentException>(
            () => new HandlerContext<PrintJob>(Guid.Empty, new PrintJob("Quarterly report")));

        Assert.Equal("requestId", error.ParamName);
    }

    [Fact]
    public void CarriesAValueTypeInput()
    {
        var context = new HandlerContext<int>(Guid.NewGuid(), 42);

        Assert.Equal(42, context.Input);
    }

    private sealed record PrintJob(string Title);
}

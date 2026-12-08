using Xunit;

namespace KrapkaNet.Messaging.Abstractions.Tests;

public class MessageRoutesTests
{
    [Fact]
    public void RoutesApplicationMessagesAndEventsByTheirTypeNames()
    {
        var routes = new MessageRoutes([typeof(IssueInvoice), typeof(InvoiceIssued)],
            new Dictionary<string, Type> { ["invoice.issued"] = typeof(InvoiceIssued) });

        Assert.Equal("IssueInvoice", MessageRoutes.NameOf<IssueInvoice>());
        Assert.Equal("InvoiceIssued", MessageRoutes.NameOf(typeof(InvoiceIssued)));
        Assert.Equal("InvoiceIssued", routes.GetKey(typeof(InvoiceIssued)));
        Assert.Equal(typeof(IssueInvoice), routes.Resolve("IssueInvoice"));
        Assert.Equal(typeof(InvoiceIssued), routes.Resolve("InvoiceIssued"));
        Assert.Equal(typeof(InvoiceIssued), routes.Resolve("invoice.issued"));
        Assert.Null(routes.Resolve("invoiceissued"));
        Assert.Equal(3, routes.Bindings.Count);
    }

    [Fact]
    public void RejectsDifferentTypesWithTheSameSimpleName()
    {
        Assert.Throws<ArgumentException>(() => new MessageRoutes([typeof(System.Timers.Timer), typeof(System.Threading.Timer)]));
        var routes = new MessageRoutes([typeof(System.Timers.Timer)]);
        Assert.Throws<ArgumentException>(() => routes.GetKey(typeof(System.Threading.Timer)));
    }

    [Fact]
    public void RejectsAnAliasThatWouldReplaceAnotherMessageName()
    {
        var aliases = new Dictionary<string, Type> { [nameof(IssueInvoice)] = typeof(InvoiceIssued) };
        Assert.Throws<ArgumentException>(() => new MessageRoutes([typeof(IssueInvoice), typeof(InvoiceIssued)], aliases));
    }

    private sealed record IssueInvoice(Guid InvoiceId);
    private sealed record InvoiceIssued(Guid InvoiceId);
}

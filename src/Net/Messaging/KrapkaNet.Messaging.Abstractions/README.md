# KrapkaNet.Messaging.Abstractions

`IMessageBusClient<TRequest, TReply>` sends a typed request and awaits its reply. A caller can depend on a single request/reply pair, such as `IMessageBusClient<GetInvoice, InvoiceDetails>`. The request type defines any application identifiers. The transport correlates concurrent calls.

`IMessageBusWorker<TMessage>` runs a subscription for one delivery type and reports when it is ready. Its handler receives the delivery and a cancellation token. `IMessagePublisher<TMessage>` publishes a message and completes when the transport accepts it. Applications choose their payloads, routes, and handler behavior.

`MessageRoutes` maps case-sensitive routing keys to the message types registered for one consumer. By default the key is the CLR type's simple name. Register an alias to continue accepting an older key during an independent deployment or while durable messages remain queued.

```csharp
using KrapkaNet.Messaging.Abstractions;

var routes = new MessageRoutes(
    [typeof(IssueInvoice), typeof(GetInvoice), typeof(InvoiceIssued)],
    new Dictionary<string, Type> { ["invoice.issued"] = typeof(InvoiceIssued) });

var key = routes.GetKey(typeof(InvoiceIssued));    // "InvoiceIssued"
var type = routes.Resolve("invoice.issued");       // typeof(InvoiceIssued)
```

The constructor rejects ambiguous names and aliases. `GetKey` verifies that the exact message type is registered. `Resolve` returns null for an unknown key. `Bindings` includes both canonical names and aliases so a provider can bind its queue to every accepted key.

`IDurableBusRequest` marks messages for which a provider should use durable delivery. `MessageBusUnavailableException` reports a transport failure. A caller that times out can still have a command in flight.

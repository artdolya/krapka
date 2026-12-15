# KrapkaNet.Messaging.Routing

`MessageRoutes` maps case-sensitive routing keys to the message types registered for one consumer. By default the key is the CLR type's simple name. Register an alias to continue accepting an older key during an independent deployment or while durable messages remain queued.

```csharp
using KrapkaNet.Messaging.Routing;

var routes = new MessageRoutes(
    [typeof(IssueInvoice), typeof(GetInvoice), typeof(InvoiceIssued)],
    new Dictionary<string, Type> { ["invoice.issued"] = typeof(InvoiceIssued) });

var key = routes.GetKey(typeof(InvoiceIssued));    // "InvoiceIssued"
var type = routes.Resolve("invoice.issued");       // typeof(InvoiceIssued)
```

The constructor rejects ambiguous names and aliases. `GetKey` verifies that the exact message type is registered. `Resolve` returns null for an unknown key. `Bindings` includes both canonical names and aliases so a provider can bind its queue to every accepted key.

The route table is independent of the transport. The bus contracts are in `KrapkaNet.Messaging.Abstractions`.

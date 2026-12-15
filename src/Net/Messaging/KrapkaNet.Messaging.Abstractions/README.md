# KrapkaNet.Messaging.Abstractions

`IMessageBusClient<TRequest, TReply>` sends a typed request and awaits its reply. A caller can depend on a single request/reply pair, such as `IMessageBusClient<GetInvoice, InvoiceDetails>`. The request type defines any application identifiers. The transport correlates concurrent calls.

`IMessageBusWorker<TMessage>` runs a subscription for one delivery type and reports when it is ready. Its handler receives the delivery and a cancellation token. `IMessagePublisher<TMessage>` publishes a message and completes when the transport accepts it. Applications choose their payloads, routes, and handler behavior.

`IDurableBusRequest` marks messages for which a provider should use durable delivery. `MessageBusUnavailableException` reports a transport failure. A caller that times out can still have a command in flight.

This package holds the contracts only. `KrapkaNet.Messaging.Routing` supplies `MessageRoutes`, which maps routing keys to message types.

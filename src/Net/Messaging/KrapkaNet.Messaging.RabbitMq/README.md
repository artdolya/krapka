# KrapkaNet.Messaging.RabbitMq

`RabbitMqConnection` manages RabbitMQ channels for JSON publications and deliveries. Supply connection settings, an exchange declaration callback and a logger. The application owns its routing keys, queue names, durability settings and bindings.

```csharp
await using var connection = new RabbitMqConnection(settings, DeclareExchangeAsync, logger);
await connection.ConsumeAsync<InvoiceIssued>(
    PrepareInvoiceQueueAsync,
    (_, invoice, _, token) => handler.HandleAsync(invoice, token),
    readiness: null,
    stoppingToken: stoppingToken);
```

`PrepareInvoiceQueueAsync(IChannel, CancellationToken)` declares the exchange, queue and bindings and returns the queue name. The consumer runs it again after reconnecting. Each subscription uses a separate channel, prefetches one delivery, and acknowledges after the handler succeeds. A deserializer can throw `JsonException` to reject malformed payloads without requeueing. Handler or acknowledgement failures close the channel, allowing RabbitMQ to redeliver outstanding work. Handlers must tolerate repeated deliveries.

`PublishAsync` serializes concurrent publications on a publisher-confirm channel. By default, before the first publish to a named exchange on that channel, it calls `DeclareExchangeAsync(IChannel, string, CancellationToken)` to declare the application's topology. Set `ensureTopology: false` to publish to an exchange and bindings provisioned by another component. The caller supplies message properties, including persistence, and selects mandatory routing when an unroutable message should fail. The default exchange supports direct replies to a caller's reply queue.

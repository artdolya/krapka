# KrapkaNet.Handling.Requests.AspNetCore

Pass the assembly containing your HTTP request handlers to `MapRequests`. The library targets .NET 8 and uses the ASP.NET Core shared framework.

`MapRequests` scans the assembly for concrete `IRequestHandler<TRequest, TResult>` implementations. It reads the route alias from the handler and registers the HTTP methods declared by the request. Duplicate method and route combinations fail at startup.

```csharp
using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions.Handlers;
using KrapkaNet.Handling.Requests.Abstractions.Requests;
using KrapkaNet.Handling.Requests.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IHandlerContext>(_ => new RequestScope(Guid.NewGuid()));
var app = builder.Build();
app.MapRequests(typeof(Program).Assembly);
app.Run();

internal sealed record RequestScope(Guid RequestId) : IHandlerContext;
internal sealed record BookRequest(Guid Id) : IGetRequest, IByIdRequest;
internal sealed record BookResult(Guid BookId, Guid RequestId);

[RequestAlias("books")]
internal sealed class BookHandler : IRequestHandler<BookRequest, BookResult>
{
    public Task<BookResult> Handle(IHandlerContext<BookRequest> context, CancellationToken cancellationToken) =>
        Task.FromResult(new BookResult(context.Input.Id, context.RequestId));
}
```

This maps `GET /books/{id:guid}` and binds the route ID to `BookRequest`. GET inputs use ASP.NET Core's `[AsParameters]` binding for route and query values.

For `POST /books`, implement `IPostRequest` on the JSON body type. For `POST /books/{id:guid}`, implement both `IPostRequest` and `IByIdRequest`. The caller can omit `Id` from the JSON body. The handler receives the ID from the URL, even when the body includes an ID. A request implementing both verb interfaces maps to both methods.

The adapter uses the scoped request ID, passes the HTTP cancellation token to `Handle`, and infers response metadata from `TResult`. Place endpoint attributes such as `ProducesResponseType` on the handler class or its `Handle` implementation. Call `MapRequests` on a route group to share a URL prefix, authorization or CORS policy.

The adapter resolves a registered handler by concrete type from the request's service provider. Otherwise it constructs the handler with dependencies from that scope and schedules disposable handlers for cleanup when the response completes.

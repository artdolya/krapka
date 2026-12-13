# KrapkaNet.Handling.Requests.Abstractions

Declare the HTTP method on the request with `IGetRequest` or `IPostRequest` from `KrapkaNet.Handling.Requests.Abstractions.Requests`. For either method, also implement `IByIdRequest` when the URL identifies a resource. Its `Guid Id` carries the route parameter into the handler.

Implement `IRequestHandler<TRequest, TResult>` on a class and annotate it with `[RequestAlias("…")]`. Its instance method `Task<TResult> Handle(IHandlerContext<TRequest> context, CancellationToken cancellationToken)` receives the bound request in `context.Input` and the current request ID in `context.RequestId`. Declare dependencies in the constructor.

Register the application's per-request ID source as a scoped `IHandlerContext` from `KrapkaNet.Handling.Abstractions`. To test a handler directly, construct it with its dependencies and call `Handle(new HandlerContext<TRequest>(requestId, input), cancellationToken)`. `KrapkaNet.Handling.Context` supplies `HandlerContext<TInput>`.

The contracts target .NET 8. Use `KrapkaNet.Handling.Requests.AspNetCore` to discover and register handlers in an ASP.NET Core application.

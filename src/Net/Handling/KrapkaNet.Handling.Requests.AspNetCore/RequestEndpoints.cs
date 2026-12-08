using KrapkaNet.Handling.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions;
using KrapkaNet.Handling.Requests.Abstractions.Handlers;
using KrapkaNet.Handling.Requests.Abstractions.Helpers;
using KrapkaNet.Handling.Requests.Abstractions.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Reflection;
using System.Text.Json;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace KrapkaNet.Handling.Requests.AspNetCore;

/// <summary>Maps an application's request handlers to ASP.NET Core endpoints.</summary>
public static class RequestEndpoints
{
    /// <summary>Maps handlers in the supplied assembly using the HTTP methods declared by their request types.</summary>
    public static void MapRequests(this IEndpointRouteBuilder endpoints, Assembly requestAssembly)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(requestAssembly);

        var routes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var mapHandler = typeof(RequestEndpoints).GetMethod(nameof(MapHandler), BindingFlags.NonPublic | BindingFlags.Static)!;
        foreach (var handlerType in requestAssembly.DefinedTypes)
        {
            if (!handlerType.IsClass || handlerType.IsAbstract || handlerType.ContainsGenericParameters)
                continue;

            foreach (var contract in handlerType.ImplementedInterfaces)
            {
                if (!contract.IsGenericType || contract.GetGenericTypeDefinition() != typeof(IRequestHandler<,>))
                    continue;

                var alias = handlerType.GetCustomAttribute<RequestAliasAttribute>()?.Alias?.Trim('/');
                if (string.IsNullOrWhiteSpace(alias))
                    throw new InvalidOperationException($"{handlerType.Name} needs a route alias in [RequestAlias].");

                var arguments = contract.GenericTypeArguments;
                var map = mapHandler.MakeGenericMethod(handlerType, arguments[0], arguments[1])
                    .CreateDelegate<Action<IEndpointRouteBuilder, string, HashSet<string>>>();
                map(endpoints, $"/{alias}", routes);
            }
        }
    }

    private static void MapHandler<THandler, TRequest, TResult>(IEndpointRouteBuilder endpoints, string path, HashSet<string> routes)
        where THandler : class, IRequestHandler<TRequest, TResult>
        where TRequest : IRequest
    {
        var requestType = typeof(TRequest);
        var methods = requestType.GetInterfaces().Append(requestType).Select(GetHttpMethod).OfType<string>().ToArray();
        if (methods.Length == 0)
            throw new InvalidOperationException($"{requestType.Name} must implement a supported HTTP request interface.");
        if (requestType.IsAbstract || requestType.IsInterface)
            throw new InvalidOperationException($"Declare a concrete input for {typeof(THandler).Name} so ASP.NET can bind {requestType.Name}.");

        var implementation = typeof(THandler).GetInterfaceMap(typeof(IHandler<IHandlerContext<TRequest>, TResult>))
            .TargetMethods.Single();
        var metadata = typeof(THandler).GetCustomAttributes(inherit: true)
            .Concat(implementation.GetCustomAttributes(inherit: true)).ToArray();
        var hasId = requestType.IsAssignableTo(typeof(IByIdRequest));
        var pattern = hasId ? $"{path}/{{id:guid}}" : path;
        foreach (var method in methods)
        {
            if (!routes.Add($"{method} {pattern}"))
                throw new InvalidOperationException($"More than one {method} handler declares '{pattern}'.");
            RouteHandlerBuilder endpoint;
            if (method == HttpMethods.Get)
                endpoint = endpoints.MapGet(pattern, ([AsParameters] TRequest input, HttpContext http, CancellationToken token) => Invoke(input, http, token));
            else if (hasId)
                endpoint = MapPostById<TRequest, TResult>(endpoints, pattern, Invoke);
            else
                endpoint = endpoints.MapPost(pattern, ([FromBody] TRequest input, HttpContext http, CancellationToken token) => Invoke(input, http, token));
            endpoint.WithMetadata(metadata);
        }

        static Task<TResult> Invoke(TRequest input, HttpContext http, CancellationToken token)
        {
            var services = http.RequestServices;
            var context = services.GetRequiredService<IHandlerContext>().WithInput(input);
            var handler = services.GetService<THandler>();
            if (handler is null)
            {
                handler = ActivatorUtilities.CreateInstance<THandler>(services);
                if (handler is IAsyncDisposable asyncDisposable)
                    http.Response.RegisterForDisposeAsync(asyncDisposable);
                else if (handler is IDisposable disposable)
                    http.Response.RegisterForDispose(disposable);
            }
            return handler.Handle(context, token);
        }
    }

    private static RouteHandlerBuilder MapPostById<TRequest, TResult>(IEndpointRouteBuilder endpoints, string pattern,
        Func<TRequest, HttpContext, CancellationToken, Task<TResult>> invoke) where TRequest : IRequest
    {
        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;
        var binder = new RouteIdBody<TRequest>(options);
        var endpoint = endpoints.MapPost(pattern, (Guid id, [FromBody] JsonElement body, HttpContext http, CancellationToken token) =>
            invoke(binder.Read(id, body), http, token));
        endpoint.Accepts<TRequest>("application/json");
        return endpoint.AddEndpointFilter(async (context, next) =>
        {
            try
            {
                return await next(context);
            }
            catch (RouteIdBody<TRequest>.BindingException)
            {
                return Results.BadRequest();
            }
        });
    }

    private static string? GetHttpMethod(Type contract) => contract switch
    {
        _ when contract == typeof(IGetRequest) => HttpMethods.Get,
        _ when contract == typeof(IPostRequest) => HttpMethods.Post,
        _ => null
    };
}

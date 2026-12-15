using System;
using System.Collections.Concurrent;
using KrapkaNet.Handling.Commands.Abstractions;
using KrapkaNet.Handling.Context;

namespace KrapkaNet.Handling.Commands;

/// <summary>Maps case-sensitive route names to typed command parsers and handlers.</summary>
/// <typeparam name="TRequest">The input passed to the route's parser.</typeparam>
/// <typeparam name="TCommand">The common command type exposed after binding. Use object for unrelated types.</typeparam>
/// <typeparam name="TState">The application state supplied to each handler stage.</typeparam>
/// <typeparam name="TResult">The result returned by either handler stage.</typeparam>
public sealed class CommandRouter<TRequest, TCommand, TState, TResult> where TCommand : class
{
    private readonly ConcurrentDictionary<string, Func<Guid, TRequest, BoundCommand<TCommand, TState, TResult>?>> _routes =
        new(StringComparer.Ordinal);

    /// <summary>Registers a route with a parser and its corresponding handler. A parser returns null for invalid input.</summary>
    /// <exception cref="ArgumentException">The route is blank or already registered.</exception>
    public void Register<T>(string route, Func<TRequest, T?> parse, ICommandHandler<T, TState, TResult> handler)
        where T : class, TCommand
    {
        if (string.IsNullOrWhiteSpace(route))
            throw new ArgumentException("A command route is required.", nameof(route));
        if (parse is null)
            throw new ArgumentNullException(nameof(parse));
        if (handler is null)
            throw new ArgumentNullException(nameof(handler));

        BoundCommand<TCommand, TState, TResult>? BindRequest(Guid requestId, TRequest request)
        {
            var command = parse(request);
            if (command is null)
                return null;

            var context = new HandlerContext<T>(requestId, command);
            return new(command,
                (state, token) => handler.AcceptAsync(new CommandContext<T, TState>(context, state), token),
                (state, token) => handler.Handle(new CommandContext<T, TState>(context, state), token));
        }

        if (!_routes.TryAdd(route, BindRequest))
            throw new ArgumentException($"The command route '{route}' is already registered.", nameof(route));
    }

    /// <summary>Binds a parsed command and its request ID. Returns null for an unknown route or rejected input.</summary>
    public BoundCommand<TCommand, TState, TResult>? Bind(string? route, Guid requestId, TRequest request) =>
        route is not null && _routes.TryGetValue(route, out var bind) ? bind(requestId, request) : null;
}

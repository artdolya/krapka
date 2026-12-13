using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using KrapkaNet.Handling.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace KrapkaNet.Handling.DependencyInjection;

/// <summary>Registers the handlers of an assembly in a service collection.</summary>
public static class HandlerServiceCollectionExtensions
{
    /// <summary>Registers every handler class of the assembly under each handler contract that it implements.</summary>
    /// <remarks>
    /// <para>A handler class is a class that can be created and implements <see cref="IHandler{TContext, TResult}"/>,
    /// directly or through a contract that inherits it. Abstract classes and private nested classes are left out.</para>
    /// <para>A class is registered under its most specific contracts only. A class that implements a contract
    /// derived from <see cref="IHandler{TContext, TResult}"/> is resolved through that contract, and not through
    /// the base interface.</para>
    /// <para>A generic handler class with one type parameter is registered once for every type that fits the
    /// constraints of that parameter. The types are looked for in the assemblies that declare the constraints
    /// and in the assembly of the handler.</para>
    /// </remarks>
    /// <param name="services">The collection that receives the registrations.</param>
    /// <param name="assembly">The assembly to search for handler classes.</param>
    /// <param name="lifetime">The lifetime of every registered handler. A handler is scoped unless stated otherwise.</param>
    /// <returns>The same collection, for chaining.</returns>
    /// <exception cref="InvalidOperationException">Two classes implement the same contract, a contract was already
    /// registered with another implementation, or a generic handler class cannot be closed over a type.</exception>
    public static IServiceCollection AddHandlers(this IServiceCollection services, Assembly assembly,
        ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        if (services is null)
            throw new ArgumentNullException(nameof(services));
        if (assembly is null)
            throw new ArgumentNullException(nameof(assembly));

        return services.AddHandlers(LoadableTypes(assembly).Where(type => !type.IsNestedPrivate), lifetime);
    }

    internal static IServiceCollection AddHandlers(this IServiceCollection services, IEnumerable<Type> types,
        ServiceLifetime lifetime)
    {
        foreach (var type in types.Where(IsHandlerClass))
        {
            foreach (var implementation in Close(type))
            {
                foreach (var contract in MostSpecificContracts(implementation))
                    Register(services, contract, implementation, lifetime);
            }
        }

        return services;
    }

    private static bool IsHandlerClass(Type type) =>
        type.IsClass && !type.IsAbstract && !type.IsDefined(typeof(CompilerGeneratedAttribute), false) &&
        type.GetInterfaces().Any(IsHandlerContract);

    private static bool IsHandler(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IHandler<,>);

    private static bool IsHandlerContract(Type type) => IsHandler(type) || type.GetInterfaces().Any(IsHandler);

    // A contract that another contract of the same class inherits would make two classes compete for one service.
    private static IEnumerable<Type> MostSpecificContracts(Type implementation)
    {
        var contracts = implementation.GetInterfaces().Where(IsHandlerContract).ToArray();
        return contracts.Where(contract => !contracts.Any(other => other != contract && other.GetInterfaces().Contains(contract)));
    }

    private static IReadOnlyList<Type> Close(Type type)
    {
        if (!type.IsGenericTypeDefinition)
            return new[] { type };

        var parameters = type.GetGenericArguments();
        if (parameters.Length != 1)
        {
            throw new InvalidOperationException(
                $"The generic handler {type} cannot be registered, because it has more than one type parameter.");
        }

        var constraints = parameters[0].GetGenericParameterConstraints();
        if (constraints.Length == 0)
        {
            throw new InvalidOperationException(
                $"The generic handler {type} cannot be registered, because its type parameter names no base class " +
                "or interface by which its types could be found.");
        }

        var closed = new List<Type>();
        var candidates = constraints.Select(constraint => constraint.Assembly).Append(type.Assembly).Distinct()
            .SelectMany(LoadableTypes)
            .Where(candidate => (candidate.IsClass || candidate.IsValueType) && !candidate.IsAbstract &&
                !candidate.IsGenericTypeDefinition && constraints.All(constraint => constraint.IsAssignableFrom(candidate)));
        foreach (var candidate in candidates)
        {
            try
            {
                closed.Add(type.MakeGenericType(candidate));
            }
            catch (ArgumentException)
            {
                // The candidate breaks a constraint that a base class or an interface cannot express, such as new().
            }
        }

        if (closed.Count == 0)
        {
            throw new InvalidOperationException(
                $"The generic handler {type} cannot be registered, because no type fits the constraints of its type parameter.");
        }

        return closed;
    }

    private static void Register(IServiceCollection services, Type contract, Type implementation, ServiceLifetime lifetime)
    {
        var existing = services.FirstOrDefault(descriptor => descriptor.ServiceType == contract);
        if (existing is null)
        {
            services.Add(new ServiceDescriptor(contract, implementation, lifetime));
            return;
        }

        // Registering the same assembly twice changes nothing.
        if (existing.ImplementationType == implementation)
            return;

        var other = existing.ImplementationType?.ToString() ?? "a registration that was made earlier";
        throw new InvalidOperationException($"Two handlers are registered for {contract}: {other} and {implementation}.");
    }

    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException error)
        {
            return error.Types.Where(type => type != null).Select(type => type!);
        }
    }
}

using System.Collections.Frozen;

namespace KrapkaNet.Messaging.Abstractions;

/// <summary>Maps case-sensitive routing keys to explicitly registered message types.</summary>
public sealed class MessageRoutes
{
    public MessageRoutes(IEnumerable<Type> messageTypes, IReadOnlyDictionary<string, Type>? aliases = null)
    {
        ArgumentNullException.ThrowIfNull(messageTypes);
        var bindings = new Dictionary<string, Type>(StringComparer.Ordinal);
        foreach (var messageType in messageTypes)
        {
            var key = NameOf(messageType);
            if (!bindings.TryAdd(key, messageType))
                throw new ArgumentException($"More than one registration uses the message name '{key}'.", nameof(messageTypes));
        }

        if (aliases is not null)
        {
            foreach (var (alias, messageType) in aliases)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(alias);
                if (!bindings.TryGetValue(NameOf(messageType), out var registered) || registered != messageType)
                    throw new ArgumentException($"Alias '{alias}' refers to unregistered message type '{messageType}'.", nameof(aliases));
                if (!bindings.TryAdd(alias, messageType) && bindings[alias] != messageType)
                    throw new ArgumentException($"Alias '{alias}' is already bound to another message type.", nameof(aliases));
            }
        }

        Bindings = bindings.ToFrozenDictionary(StringComparer.Ordinal);
    }

    public IReadOnlyDictionary<string, Type> Bindings { get; }

    public static string NameOf(Type messageType)
    {
        ArgumentNullException.ThrowIfNull(messageType);
        return messageType.Name;
    }

    public static string NameOf<TMessage>() => NameOf(typeof(TMessage));

    public string GetKey(Type messageType)
    {
        var key = NameOf(messageType);
        if (Resolve(key) != messageType)
            throw new ArgumentException($"Message type '{messageType}' is not registered on this route table.", nameof(messageType));
        return key;
    }

    public Type? Resolve(string key) => Bindings.GetValueOrDefault(key);
}

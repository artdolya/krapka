namespace KrapkaNet.Handling.Requests.Abstractions;

/// <summary>Sets a request handler's route relative to the endpoint group.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequestAliasAttribute(string alias) : Attribute
{
    /// <summary>Gets the route alias.</summary>
    public string Alias { get; } = alias;
}

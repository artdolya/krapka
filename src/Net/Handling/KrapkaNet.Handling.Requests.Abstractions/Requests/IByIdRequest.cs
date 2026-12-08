namespace KrapkaNet.Handling.Requests.Abstractions.Requests;

/// <summary>A request that identifies a resource by its route ID.</summary>
public interface IByIdRequest : IRequest
{
    /// <summary>Gets the resource ID from the route.</summary>
    Guid Id { get; }
}

using KrapkaNet.Handling.Requests.Abstractions.Requests;
using System.Buffers;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace KrapkaNet.Handling.Requests.AspNetCore;

internal sealed class RouteIdBody<TRequest> where TRequest : IRequest
{
    private readonly JsonTypeInfo<TRequest> _typeInfo;
    private readonly StringComparison _comparison;
    private readonly string _idName;

    public RouteIdBody(JsonSerializerOptions options)
    {
        const string name = nameof(IByIdRequest.Id);
        _typeInfo = (JsonTypeInfo<TRequest>)options.GetTypeInfo(typeof(TRequest));
        _comparison = options.PropertyNameCaseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var property = _typeInfo.Properties.FirstOrDefault(property => property.AttributeProvider is PropertyInfo member && member.Name == name);
        _idName = property?.Name
            ?? typeof(TRequest).GetProperty(name)?.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name
            ?? options.PropertyNamingPolicy?.ConvertName(name) ?? name;
    }

    public TRequest Read(Guid id, JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
            throw new BindingException();

        // Supply the route value before the JSON constructor runs, including for immutable records.
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            foreach (var property in body.EnumerateObject())
            {
                if (!property.Name.Equals(_idName, _comparison))
                    property.WriteTo(writer);
            }
            writer.WriteString(_idName, id);
            writer.WriteEndObject();
        }

        TRequest? input;
        try
        {
            input = JsonSerializer.Deserialize(buffer.WrittenSpan, _typeInfo);
        }
        catch (JsonException ex)
        {
            throw new BindingException(ex);
        }
        if (input is not IByIdRequest byId || byId.Id != id)
            throw new BindingException();
        return input;
    }

    internal sealed class BindingException(Exception? inner = null) : Exception("Invalid request body for the route ID.", inner);
}

using JsonApiClient.Interfaces;
using JsonApiSerializer;
using Newtonsoft.Json;

namespace JsonApiClient.Models;

/// <summary>
/// Represents the result of a single operation within an atomic operations request.
/// </summary>
public class AtomicOperationResult
{
    private readonly string? _rawData;

    internal AtomicOperationResult(string? rawData) => _rawData = rawData;

    /// <summary>Whether this result contains a resource data object.</summary>
    public bool HasData => !string.IsNullOrEmpty(_rawData) && _rawData != "null";

    /// <summary>Deserializes the result data into the specified resource type.</summary>
    public T? Deserialize<T>() where T : class, IJsonApiResource
    {
        if (!HasData) return null;
        return JsonConvert.DeserializeObject<T>($"{{\"data\":{_rawData}}}", new JsonApiSerializerSettings());
    }
}

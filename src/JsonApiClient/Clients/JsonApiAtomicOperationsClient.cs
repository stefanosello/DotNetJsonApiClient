using System.Net;
using System.Net.Http.Headers;
using JsonApiClient.Exceptions;
using JsonApiClient.Extensions;
using JsonApiClient.Interfaces;
using JsonApiClient.Models;
using JsonApiClient.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JsonApiClient.Clients;

internal class JsonApiAtomicOperationsClient(
    IHttpClientFactory httpClientFactory,
    string clientId,
    JsonApiClientOptions options) : IJsonApiAtomicOperationsClient
{
    private readonly JsonApiClientOptions _options = options;
    private const string AtomicExtUri = "https://jsonapi.org/ext/atomic";
    private readonly List<JObject> _operations = [];

    public IJsonApiAtomicOperationsClient Add<TEntity>(TEntity entity) where TEntity : class, IJsonApiResource
    {
        _operations.Add(new JObject
        {
            ["op"] = "add",
            ["data"] = JsonApiBodySerializer.BuildResourceObject(entity)
        });
        return this;
    }

    public IJsonApiAtomicOperationsClient Update<TEntity>(TEntity entity) where TEntity : class, IJsonApiResource
    {
        _operations.Add(new JObject
        {
            ["op"] = "update",
            ["data"] = JsonApiBodySerializer.BuildResourceObject(entity)
        });
        return this;
    }

    public IJsonApiAtomicOperationsClient Remove<TEntity>(object id) where TEntity : class, IJsonApiResource
    {
        _operations.Add(new JObject
        {
            ["op"] = "remove",
            ["ref"] = new JObject
            {
                ["type"] = typeof(TEntity).GetResourceTypeName(),
                ["id"] = id.ToString()
            }
        });
        return this;
    }

    public async Task<List<AtomicOperationResult>> ExecuteAsync(
        string operationsPath = "/operations",
        CancellationToken cancellationToken = default)
    {
        if (_operations.Count == 0)
            throw new InvalidOperationException(
                "No operations have been queued. Call Add, Update, or Remove before ExecuteAsync.");

        var contentType = $"application/vnd.api+json;ext=\"{AtomicExtUri}\"";
        var requestBody = new JObject { ["atomic:operations"] = new JArray(_operations) }.ToString(Formatting.None);

        using var httpClient = httpClientFactory.CreateClient(clientId);

        var request = new HttpRequestMessage(HttpMethod.Post, operationsPath);
        request.Headers.Accept.Add(MediaTypeWithQualityHeaderValue.Parse(contentType));
        request.Content = new StringContent(requestBody, System.Text.Encoding.UTF8);
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new JsonApiHttpException((int)response.StatusCode,
                $"Atomic operations request failed with status code {response.StatusCode}", errorContent);
        }

        if (response.StatusCode == HttpStatusCode.NoContent)
            return [];

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        return ParseAtomicResults(responseBody);
    }

    private static List<AtomicOperationResult> ParseAtomicResults(string json)
    {
        var document = JObject.Parse(json);

        if (document["atomic:results"] is not JArray resultsArray)
            return [];

        return resultsArray
            .Select(result => new AtomicOperationResult(result["data"]?.ToString(Formatting.None)))
            .ToList();
    }
}

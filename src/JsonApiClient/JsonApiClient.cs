using System.Runtime.CompilerServices;
using JsonApiClient.Clients;
using JsonApiClient.Interfaces;

[assembly: InternalsVisibleTo("JsonApiClient.Tests")]

namespace JsonApiClient;

/// <summary>
/// The main entry point to the library. Provides query, mutation, and atomic operations clients
/// for interacting with <c>json:api</c> compliant APIs.
/// </summary>
/// <param name="httpClientFactory">The HTTP client factory for creating HTTP clients.</param>
/// <param name="options">Configuration options for the client.</param>
public class JsonApiClient(IHttpClientFactory httpClientFactory, JsonApiClientOptions? options = null) : IJsonApiClient
{
    private readonly JsonApiClientOptions _options = options ?? new JsonApiClientOptions();

    /// <inheritdoc/>
    public IJsonApiQueryClient<TEntity> Query<TEntity>() where TEntity : class, IJsonApiResource =>
        new JsonApiQueryClient<TEntity>(httpClientFactory, _options);

    /// <inheritdoc/>
    public IJsonApiMutationClient<TEntity> Mutate<TEntity>() where TEntity : class, IJsonApiResource =>
        new JsonApiMutationClient<TEntity>(httpClientFactory, _options);

    /// <inheritdoc/>
    public IJsonApiAtomicOperationsClient Operations(string clientId) =>
        new JsonApiAtomicOperationsClient(httpClientFactory, clientId, _options);
}

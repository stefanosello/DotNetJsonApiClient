namespace JsonApiClient.Interfaces;

/// <summary>
/// Provides methods to query and mutate resources on a <c>json:api</c> compliant API.
/// </summary>
public interface IJsonApiClient
{
    /// <summary>
    /// Returns a query client for building and executing read requests for the specified resource type.
    /// </summary>
    /// <typeparam name="TEntity">The main resource to be queried.</typeparam>
    IJsonApiQueryClient<TEntity> Query<TEntity>() where TEntity : class, IJsonApiResource;

    /// <summary>
    /// Returns a mutation client for creating, updating, deleting resources and managing relationships
    /// for the specified resource type.
    /// </summary>
    /// <typeparam name="TEntity">The resource type to mutate.</typeparam>
    IJsonApiMutationClient<TEntity> Mutate<TEntity>() where TEntity : class, IJsonApiResource;

    /// <summary>
    /// Returns an atomic operations client for batching multiple create/update/delete operations
    /// into a single all-or-nothing request as defined by the JSON:API Atomic Operations extension.
    /// </summary>
    /// <param name="clientId">The name of the named HTTP client to use for the operations request.</param>
    IJsonApiAtomicOperationsClient Operations(string clientId);
}

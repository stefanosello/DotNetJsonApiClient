using JsonApiClient.Models;

namespace JsonApiClient.Interfaces;

/// <summary>
/// Provides a fluent builder for JSON:API Atomic Operations extension requests.
/// All queued operations are sent as a single transaction — they all succeed or all are rolled back.
/// </summary>
public interface IJsonApiAtomicOperationsClient
{
    /// <summary>
    /// Queues a create (<c>add</c>) operation for the given resource.
    /// </summary>
    IJsonApiAtomicOperationsClient Add<TEntity>(TEntity entity) where TEntity : class, IJsonApiResource;

    /// <summary>
    /// Queues an update operation for the given resource. The entity must have a non-null <c>Id</c>.
    /// </summary>
    IJsonApiAtomicOperationsClient Update<TEntity>(TEntity entity) where TEntity : class, IJsonApiResource;

    /// <summary>
    /// Queues a delete (<c>remove</c>) operation for the given resource type and id.
    /// </summary>
    IJsonApiAtomicOperationsClient Remove<TEntity>(object id) where TEntity : class, IJsonApiResource;

    /// <summary>
    /// Sends all queued operations as a single atomic request.
    /// </summary>
    /// <param name="operationsPath">The URL path of the atomic operations endpoint (default: <c>/operations</c>).</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>
    /// A list of <see cref="AtomicOperationResult"/> corresponding to each operation,
    /// or an empty list if the server responds with 204 No Content.
    /// </returns>
    Task<List<AtomicOperationResult>> ExecuteAsync(string operationsPath = "/operations", CancellationToken cancellationToken = default);
}

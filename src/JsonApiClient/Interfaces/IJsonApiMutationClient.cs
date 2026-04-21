using System.Linq.Expressions;

namespace JsonApiClient.Interfaces;

/// <summary>
/// Provides methods for creating, updating, deleting resources and managing relationships
/// on a <c>json:api</c> compliant API.
/// </summary>
/// <typeparam name="TEntity">The resource type to mutate.</typeparam>
public interface IJsonApiMutationClient<TEntity> where TEntity : class, IJsonApiResource
{
    /// <summary>
    /// Creates a new resource via <c>POST /namespace/type</c>.
    /// </summary>
    /// <param name="entity">The resource to create.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The created resource as returned by the server, or <c>null</c> if the server responds with 204.</returns>
    Task<TEntity?> CreateAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing resource via <c>PATCH /namespace/type/{id}</c>.
    /// </summary>
    /// <param name="entity">The resource to update. Must have a non-null <c>Id</c>.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <returns>The updated resource as returned by the server, or <c>null</c> if the server responds with 204.</returns>
    Task<TEntity?> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a resource via <c>DELETE /namespace/type/{id}</c>.
    /// </summary>
    /// <param name="id">The identifier of the resource to delete.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task DeleteAsync(object id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds members to a to-many relationship via <c>POST /namespace/type/{resourceId}/relationships/{rel}</c>.
    /// This is additive — existing members are not affected.
    /// </summary>
    Task AddToRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, IEnumerable<TRelated>?>> relationshipSelector,
        IEnumerable<TRelated> related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource;

    /// <summary>
    /// Replaces a to-one relationship via <c>PATCH /namespace/type/{resourceId}/relationships/{rel}</c>.
    /// Pass <c>null</c> to clear the relationship.
    /// </summary>
    Task SetRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, TRelated?>> relationshipSelector,
        TRelated? related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource;

    /// <summary>
    /// Replaces all members of a to-many relationship via <c>PATCH /namespace/type/{resourceId}/relationships/{rel}</c>.
    /// </summary>
    Task SetToManyRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, IEnumerable<TRelated>?>> relationshipSelector,
        IEnumerable<TRelated> related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource;

    /// <summary>
    /// Removes specific members from a to-many relationship via
    /// <c>DELETE /namespace/type/{resourceId}/relationships/{rel}</c>.
    /// </summary>
    Task RemoveFromRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, IEnumerable<TRelated>?>> relationshipSelector,
        IEnumerable<TRelated> related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource;
}

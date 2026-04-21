using System.Linq.Expressions;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using JsonApiClient.Attributes;
using JsonApiClient.Exceptions;
using JsonApiClient.Extensions;
using JsonApiClient.Interfaces;
using JsonApiClient.Serialization;
using JsonApiSerializer;
using Newtonsoft.Json;

namespace JsonApiClient.Clients;

internal class JsonApiMutationClient<TEntity>(IHttpClientFactory httpClientFactory, JsonApiClientOptions options)
    : IJsonApiMutationClient<TEntity> where TEntity : class, IJsonApiResource
{
    private readonly JsonApiClientOptions _options = options;
    public async Task<TEntity?> CreateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        var body = JsonApiBodySerializer.SerializeForCreate(entity);
        var response = await SendAsync(HttpMethod.Post, GetBasePath(), body, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NoContent)
            return null;

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonConvert.DeserializeObject<TEntity>(content, new JsonApiSerializerSettings());
    }

    public async Task<TEntity?> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        var id = ((IJsonApiResource)entity).Id;
        var body = JsonApiBodySerializer.SerializeForUpdate(entity);
        var response = await SendAsync(HttpMethod.Patch, $"{GetBasePath()}/{id}", body, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NoContent)
            return null;

        var content = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonConvert.DeserializeObject<TEntity>(content, new JsonApiSerializerSettings());
    }

    public async Task DeleteAsync(object id, CancellationToken cancellationToken = default)
    {
        await SendAsync(HttpMethod.Delete, $"{GetBasePath()}/{id}", null, cancellationToken);
    }

    public async Task AddToRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, IEnumerable<TRelated>?>> relationshipSelector,
        IEnumerable<TRelated> related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource
    {
        var relName = GetRelationshipName(relationshipSelector);
        var body = JsonApiBodySerializer.SerializeRelationshipData(related.Cast<IJsonApiResource>());
        await SendAsync(HttpMethod.Post, $"{GetBasePath()}/{resourceId}/relationships/{relName}", body, cancellationToken);
    }

    public async Task SetRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, TRelated?>> relationshipSelector,
        TRelated? related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource
    {
        var relName = GetRelationshipName(relationshipSelector);
        var body = JsonApiBodySerializer.SerializeRelationshipData(related);
        await SendAsync(HttpMethod.Patch, $"{GetBasePath()}/{resourceId}/relationships/{relName}", body, cancellationToken);
    }

    public async Task SetToManyRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, IEnumerable<TRelated>?>> relationshipSelector,
        IEnumerable<TRelated> related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource
    {
        var relName = GetRelationshipName(relationshipSelector);
        var body = JsonApiBodySerializer.SerializeRelationshipData(related.Cast<IJsonApiResource>());
        await SendAsync(HttpMethod.Patch, $"{GetBasePath()}/{resourceId}/relationships/{relName}", body, cancellationToken);
    }

    public async Task RemoveFromRelationshipAsync<TRelated>(
        object resourceId,
        Expression<Func<TEntity, IEnumerable<TRelated>?>> relationshipSelector,
        IEnumerable<TRelated> related,
        CancellationToken cancellationToken = default)
        where TRelated : class, IJsonApiResource
    {
        var relName = GetRelationshipName(relationshipSelector);
        var body = JsonApiBodySerializer.SerializeRelationshipData(related.Cast<IJsonApiResource>());
        await SendAsync(HttpMethod.Delete, $"{GetBasePath()}/{resourceId}/relationships/{relName}", body, cancellationToken);
    }

    private static string GetBasePath()
    {
        var type = typeof(TEntity);
        return $"/{type.GetResourceNamespace()}/{type.GetResourceName()}";
    }

    private static string GetRelationshipName<TResult>(Expression<Func<TEntity, TResult>> selector)
    {
        var body = selector.Body;
        if (body is UnaryExpression unary)
            body = unary.Operand;

        if (body is MemberExpression member)
        {
            var jsonProp = member.Member.GetCustomAttribute<JsonPropertyAttribute>();
            return jsonProp?.PropertyName ?? member.Member.Name.Uncapitalize();
        }

        throw new ArgumentException("Relationship selector must be a simple property access expression.", nameof(selector));
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string path, string? body, CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(typeof(TEntity).GetResourceHttpClientId());

        var request = new HttpRequestMessage(method, path);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.api+json"));

        if (body != null)
            request.Content = new StringContent(body, System.Text.Encoding.UTF8, "application/vnd.api+json");

        var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new JsonApiHttpException((int)response.StatusCode,
                $"HTTP request failed with status code {response.StatusCode}", content);
        }

        return response;
    }
}

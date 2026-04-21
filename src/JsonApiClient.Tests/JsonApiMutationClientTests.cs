using System.Net;
using FluentAssertions;
using JsonApiClient.Exceptions;
using JsonApiClient.Tests.Models;
using NSubstitute;
using RichardSzalay.MockHttp;

namespace JsonApiClient.Tests;

public class JsonApiMutationClientTests
{
    private static HttpClient GetMockedHttpClient(string baseUrl, MockHttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri(baseUrl) };
        return client;
    }

    // ── CreateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateAsync_Returns_Created_Entity()
    {
        const string responseBody = """
            {
              "data": {
                "type": "book",
                "id": "42",
                "attributes": { "title": "New Book" }
              }
            }
            """;

        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/books/book")
            .Respond(HttpStatusCode.Created, "application/vnd.api+json", responseBody);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var result = await new JsonApiClient(factory).Mutate<Book>()
            .CreateAsync(new Book { Title = "New Book" });

        result.Should().NotBeNull();
        result!.Id.Should().Be(42);
        result.Title.Should().Be("New Book");
    }

    [Fact]
    public async Task CreateAsync_Returns_Null_On_204()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/books/book")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var result = await new JsonApiClient(factory).Mutate<Book>()
            .CreateAsync(new Book { Title = "New Book" });

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_Throws_On_Error_Response()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/books/book")
            .Respond(HttpStatusCode.UnprocessableEntity, "application/json", "{\"errors\":[]}");

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .CreateAsync(new Book { Title = "Bad Book" });

        await act.Should().ThrowAsync<JsonApiHttpException>()
            .Where(ex => ex.StatusCode == 422);
    }

    // ── UpdateAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task UpdateAsync_Returns_Updated_Entity()
    {
        const string responseBody = """
            {
              "data": {
                "type": "book",
                "id": "1",
                "attributes": { "title": "Updated Title" }
              }
            }
            """;

        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/1")
            .Respond(HttpStatusCode.OK, "application/vnd.api+json", responseBody);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var result = await new JsonApiClient(factory).Mutate<Book>()
            .UpdateAsync(new Book { Id = 1, Title = "Updated Title" });

        result.Should().NotBeNull();
        result!.Title.Should().Be("Updated Title");
    }

    [Fact]
    public async Task UpdateAsync_Returns_Null_On_204()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/1")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var result = await new JsonApiClient(factory).Mutate<Book>()
            .UpdateAsync(new Book { Id = 1, Title = "Updated" });

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_Uses_Entity_Id_In_URL()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/7")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .UpdateAsync(new Book { Id = 7, Title = "Test" });

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task UpdateAsync_Throws_On_Error_Response()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/1")
            .Respond(HttpStatusCode.Conflict, "application/json", "{\"errors\":[]}");

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .UpdateAsync(new Book { Id = 1, Title = "Conflict" });

        await act.Should().ThrowAsync<JsonApiHttpException>()
            .Where(ex => ex.StatusCode == 409);
    }

    // ── DeleteAsync ───────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteAsync_Succeeds_On_204()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Delete, "/books/book/5")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>().DeleteAsync(5);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteAsync_Throws_On_Error_Response()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Delete, "/books/book/99")
            .Respond(HttpStatusCode.NotFound, "application/json", "{\"errors\":[]}");

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>().DeleteAsync(99);

        await act.Should().ThrowAsync<JsonApiHttpException>()
            .Where(ex => ex.StatusCode == 404);
    }

    // ── Relationship operations ───────────────────────────────────────────────

    [Fact]
    public async Task AddToRelationshipAsync_Posts_To_Relationship_Endpoint()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Post, "/books/book/1/relationships/tagsBooks")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .AddToRelationshipAsync(1, b => b.TagsBooks, [new BooksTags { Id = 10 }]);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetRelationshipAsync_Patches_To_One_Relationship_Endpoint()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/1/relationships/author")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .SetRelationshipAsync(1, b => b.Author, new Author { Id = 7 });

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetRelationshipAsync_Clears_To_One_Relationship_With_Null()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/1/relationships/author")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .SetRelationshipAsync<Author>(1, b => b.Author, null);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task SetToManyRelationshipAsync_Patches_Relationship_Endpoint()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Patch, "/books/book/1/relationships/tagsBooks")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .SetToManyRelationshipAsync(1, b => b.TagsBooks, [new BooksTags { Id = 3 }]);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task RemoveFromRelationshipAsync_Deletes_From_Relationship_Endpoint()
    {
        var handler = new MockHttpMessageHandler();
        handler.When(HttpMethod.Delete, "/books/book/1/relationships/tagsBooks")
            .Respond(HttpStatusCode.NoContent);

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("api.books").Returns(GetMockedHttpClient("https://example.com", handler));

        var act = async () => await new JsonApiClient(factory).Mutate<Book>()
            .RemoveFromRelationshipAsync(1, b => b.TagsBooks, [new BooksTags { Id = 10 }]);

        await act.Should().NotThrowAsync();
    }
}
